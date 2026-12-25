using System.Security.Claims;
using System.Security.Cryptography;
using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Cartificial.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Web.Services;

// The saved conversations of the current visitor. A logged-in user's messages are found by user ID,
// a guest's messages by a random ID in a cookie.
public class ChatHistoryService
{
    private const string GuestCookie = "Cartificial.Chat";

    private readonly ApplicationDbContext _db;
    private readonly HttpContext _http;

    public ChatHistoryService(ApplicationDbContext db, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _http = httpContextAccessor.HttpContext!; // this service is used only during a web request
    }

    public string? UserId => _http.User.FindFirstValue(ClaimTypes.NameIdentifier);
    private string? GuestId => _http.Request.Cookies[GuestCookie];

    // The only place that decides whose messages they are. Every method below starts here, so the ID
    // of someone else's conversation finds nothing.
    private IQueryable<ChatMessage> CurrentMessages()
    {
        var (userId, guestId) = (UserId, GuestId);
        return userId != null
            ? _db.ChatMessages.Where(m => m.UserId == userId)
            : _db.ChatMessages.Where(m => m.GuestId != null && m.GuestId == guestId);
    }

    // The visitor's conversations, the last used one first. The title is the first question.
    public async Task<List<ConversationRowViewModel>> GetConversationsAsync(int count)
    {
        var groups = await CurrentMessages()
            .GroupBy(m => m.ConversationId)
            .Select(g => new { Id = g.Key, FirstId = g.Min(m => m.Id), LastId = g.Max(m => m.Id), LastAt = g.Max(m => m.CreatedAtUtc) })
            .OrderByDescending(g => g.LastId)
            .Take(count)
            .ToListAsync();

        var firstIds = groups.Select(g => g.FirstId).ToList();
        var titles = await CurrentMessages().Where(m => firstIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Question);

        return groups.Select(g => new ConversationRowViewModel
        {
            Id = g.Id,
            Title = titles[g.FirstId],
            Date = Texts.ShowDate(g.LastAt)
        }).ToList();
    }

    // The conversation the visitor used last, or null.
    public Task<Guid?> FindLastConversationAsync()
    {
        return CurrentMessages().OrderByDescending(m => m.Id).Select(m => (Guid?)m.ConversationId).FirstOrDefaultAsync();
    }

    // The newest messages of one conversation, oldest first.
    public async Task<List<ChatMessage>> GetLatestAsync(Guid conversationId, int count)
    {
        var newest = await CurrentMessages().AsNoTracking()
            .Where(m => m.ConversationId == conversationId).OrderByDescending(m => m.Id).Take(count).ToListAsync();
        newest.Reverse();
        return newest;
    }

    public async Task AddAsync(ChatMessage message)
    {
        message.UserId = UserId;
        message.GuestId = UserId == null ? GuestId ?? await StartGuestChatAsync() : null;
        message.CreatedAtUtc = DateTime.UtcNow;
        _db.ChatMessages.Add(message);
        await _db.SaveChangesAsync();
    }

    public Task DeleteAsync(Guid conversationId)
    {
        return CurrentMessages().Where(m => m.ConversationId == conversationId).ExecuteDeleteAsync();
    }

    // Called right after login or registration, so the conversations can continue.
    public async Task MoveGuestChatAsync(string userId)
    {
        var guestId = GuestId;
        if (guestId == null)
        {
            return;
        }
        await _db.ChatMessages.Where(m => m.GuestId == guestId)
            .ExecuteUpdateAsync(set => set.SetProperty(m => m.UserId, userId).SetProperty(m => m.GuestId, (string?)null));
        _http.Response.Cookies.Delete(GuestCookie);
    }

    private async Task<string> StartGuestChatAsync()
    {
        // Nobody can open these old conversations any more, so they are deleted.
        var weekAgo = DateTime.UtcNow.AddDays(-7);
        await _db.ChatMessages.Where(m => m.GuestId != null && m.CreatedAtUtc < weekAgo).ExecuteDeleteAsync();

        // Without an expiry date the cookie disappears when the browser closes.
        // HttpOnly, Secure and SameSite are added by the cookie policy in Program.cs.
        var guestId = RandomNumberGenerator.GetHexString(32);
        _http.Response.Cookies.Append(GuestCookie, guestId);
        return guestId;
    }
}
