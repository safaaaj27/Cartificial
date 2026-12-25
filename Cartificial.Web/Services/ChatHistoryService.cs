using System.Security.Claims;
using System.Security.Cryptography;
using Cartificial.Web.Data;
using Cartificial.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Cartificial.Web.Services;

// The saved conversation of the current visitor. A logged-in user's messages are found by user ID,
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

    private string? UserId => _http.User.FindFirstValue(ClaimTypes.NameIdentifier);
    private string? GuestId => _http.Request.Cookies[GuestCookie];

    // The only place that decides whose conversation it is.
    private IQueryable<ChatMessage> CurrentMessages()
    {
        var (userId, guestId) = (UserId, GuestId);
        return userId != null
            ? _db.ChatMessages.Where(m => m.UserId == userId)
            : _db.ChatMessages.Where(m => m.GuestId != null && m.GuestId == guestId);
    }

    // The newest messages, oldest first.
    public async Task<List<ChatMessage>> GetLatestAsync(int count)
    {
        var newest = await CurrentMessages().AsNoTracking().OrderByDescending(m => m.Id).Take(count).ToListAsync();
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

    public Task ClearAsync()
    {
        return CurrentMessages().ExecuteDeleteAsync();
    }

    // Called right after login or registration, so the conversation can continue.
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
