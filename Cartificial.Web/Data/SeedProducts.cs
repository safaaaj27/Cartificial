using Cartificial.Web.Models;

namespace Cartificial.Web.Data;

// Starting products. They are inserted into the database once;
// after that, the website reads products only from the database.
public static class SeedProducts
{
    private const string Laptops = "Laptops";
    private const string Phones = "Smartphones";
    private const string Audio = "Headphones & Audio";
    private const string Tablets = "Tablets & E-readers";
    private const string Accessories = "Accessories";
    private const string Gaming = "Gaming";
    private const string Cameras = "Cameras";
    private const string Watches = "Smartwatches";

    public static List<Category> CreateCategories()
    {
        return new List<Category>
        {
            new() { Name = Laptops },
            new() { Name = Phones },
            new() { Name = Audio },
            new() { Name = Tablets },
            new() { Name = Accessories },
            new() { Name = Gaming },
            new() { Name = Cameras },
            new() { Name = Watches }
        };
    }

    public static List<Product> CreateProducts(List<Category> categories)
    {
        // Small helper so that each product below stays short.
        Product New(string category, string name, decimal price, int stock, string image,
            string description, params string[] specifications)
        {
            return new Product
            {
                Category = categories.Single(c => c.Name == category),
                Name = name,
                Price = price,
                Stock = stock,
                ImagePath = $"/images/products/{image}",
                Description = description,
                Specifications = string.Join("\n", specifications)
            };
        }

        var products = new List<Product>
        {
            // ----- Laptops -----
            New(Laptops, "Apple MacBook Air 13 (M3)", 999m, 14, "macbook-air-13-m3.jpg",
                "A thin, silent laptop without a fan, well suited to studying, office work and travel.",
                "Processor: Apple M3, 8-core CPU", "RAM: 16 GB", "Storage: 256 GB SSD",
                "Screen: 13.6-inch, 2560 x 1664", "Weight: 1.24 kg", "Operating system: macOS"),
            New(Laptops, "Apple MacBook Pro 14 (M3 Pro)", 1799m, 6, "macbook-pro-14-m3-pro.jpg",
                "A powerful laptop for programming, photo and video work, with a bright high-resolution screen.",
                "Processor: Apple M3 Pro, 11-core CPU", "RAM: 18 GB", "Storage: 512 GB SSD",
                "Screen: 14.2-inch, 3024 x 1964, 120 Hz", "Weight: 1.61 kg", "Ports: 3 x Thunderbolt 4, HDMI, SD card, headphone jack",
                "Operating system: macOS"),
            New(Laptops, "Dell XPS 13 (9340)", 1199m, 9, "dell-xps-13.jpg",
                "A compact premium Windows laptop with an aluminum body and very thin screen borders.",
                "Processor: Intel Core Ultra 7 155H", "RAM: 16 GB", "Storage: 512 GB SSD",
                "Screen: 13.4-inch, 1920 x 1200", "Ports: 2 x Thunderbolt 4", "Operating system: Windows 11"),
            New(Laptops, "Lenovo ThinkPad X1 Carbon Gen 11", 1449m, 5, "thinkpad-x1-carbon.jpg",
                "A light business laptop with a comfortable keyboard and the classic red TrackPoint.",
                "Processor: Intel Core i7-1355U", "RAM: 16 GB", "Storage: 512 GB SSD",
                "Screen: 14-inch, 1920 x 1200", "Weight: 1.12 kg", "Operating system: Windows 11 Pro"),
            New(Laptops, "Acer Aspire 5 (15.6-inch)", 629m, 18, "acer-aspire-5.jpg",
                "An affordable everyday laptop with enough memory for multitasking and a large screen.",
                "Processor: Intel Core i5-1335U", "RAM: 16 GB", "Storage: 512 GB SSD",
                "Screen: 15.6-inch, 1920 x 1080", "Operating system: Windows 11 Home"),
            New(Laptops, "ASUS Vivobook 15", 579m, 21, "asus-vivobook-15.jpg",
                "A practical laptop for students, with a full-size keyboard and a number pad.",
                "Processor: Intel Core i5-1335U", "RAM: 16 GB", "Storage: 512 GB SSD",
                "Screen: 15.6-inch, 1920 x 1080", "Weight: 1.7 kg", "Operating system: Windows 11 Home"),
            New(Laptops, "HP Pavilion 15", 549m, 11, "hp-pavilion-15.jpg",
                "A simple home laptop for browsing, documents and streaming.",
                "Processor: Intel Core i5-1335U", "RAM: 8 GB", "Storage: 512 GB SSD",
                "Screen: 15.6-inch, 1920 x 1080", "Operating system: Windows 11 Home"),
            New(Laptops, "Lenovo IdeaPad Slim 3 (15.6-inch)", 499m, 16, "lenovo-ideapad-slim-3.jpg",
                "A slim budget laptop with an AMD processor and a camera privacy shutter.",
                "Processor: AMD Ryzen 5 7530U", "RAM: 16 GB", "Storage: 512 GB SSD",
                "Screen: 15.6-inch, 1920 x 1080", "Weight: 1.62 kg", "Operating system: Windows 11 Home"),

            // ----- Smartphones -----
            New(Phones, "Apple iPhone 15", 699m, 25, "iphone-15.jpg",
                "A well-balanced iPhone with a bright screen, a 48 MP main camera and USB-C charging.",
                "Processor: Apple A16 Bionic", "Storage: 128 GB", "Screen: 6.1-inch OLED, 2556 x 1179",
                "Main camera: 48 MP", "Weight: 171 g", "Water resistance: IP68", "Connector: USB-C"),
            New(Phones, "Apple iPhone 15 Pro", 899m, 10, "iphone-15-pro.jpg",
                "A titanium iPhone with a smooth 120 Hz screen and an additional telephoto camera.",
                "Processor: Apple A17 Pro", "Storage: 128 GB", "Screen: 6.1-inch OLED, 2556 x 1179, 120 Hz",
                "Main camera: 48 MP", "Weight: 187 g", "Water resistance: IP68", "Connector: USB-C"),
            New(Phones, "Samsung Galaxy S24", 699m, 17, "galaxy-s24.jpg",
                "A compact flagship Android phone with a very bright, smooth display.",
                "RAM: 8 GB", "Storage: 128 GB", "Screen: 6.2-inch AMOLED, 2340 x 1080, 120 Hz",
                "Main camera: 50 MP", "Battery: 4000 mAh", "Weight: 167 g", "Water resistance: IP68"),
            New(Phones, "Samsung Galaxy A54 5G", 349m, 30, "galaxy-a54.jpg",
                "A mid-range Android phone with a large battery and a smooth display.",
                "RAM: 6 GB", "Storage: 128 GB", "Screen: 6.4-inch AMOLED, 2340 x 1080, 120 Hz",
                "Main camera: 50 MP", "Battery: 5000 mAh", "Weight: 202 g", "Water resistance: IP67"),
            New(Phones, "Google Pixel 8", 549m, 12, "pixel-8.jpg",
                "Google's own Android phone, known for its camera software and long update support.",
                "Processor: Google Tensor G3", "RAM: 8 GB", "Storage: 128 GB",
                "Screen: 6.2-inch OLED, 2400 x 1080, 120 Hz", "Main camera: 50 MP", "Battery: 4575 mAh", "Weight: 187 g"),
            New(Phones, "Fairphone 4", 449m, 0, "fairphone-4.jpg",
                "A repairable phone: the battery, screen and cameras can be replaced at home.",
                "Processor: Qualcomm Snapdragon 750G", "RAM: 6 GB", "Storage: 128 GB",
                "Screen: 6.3-inch LCD, 2340 x 1080", "Main camera: 48 MP", "Battery: 3905 mAh, removable", "Weight: 225 g"),
            New(Phones, "Nothing Phone (1)", 329m, 7, "nothing-phone-1.jpg",
                "An Android phone with a transparent back and light strips that show notifications.",
                "Processor: Qualcomm Snapdragon 778G+", "RAM: 8 GB", "Storage: 128 GB",
                "Screen: 6.55-inch OLED, 2400 x 1080, 120 Hz", "Main camera: 50 MP", "Battery: 4500 mAh"),

            // ----- Headphones & Audio -----
            New(Audio, "Sony WH-1000XM4", 279m, 20, "sony-wh-1000xm4.jpg",
                "Wireless over-ear headphones with strong noise cancelling, good for flights and open offices.",
                "Type: Over-ear, wireless", "Noise cancelling: Yes", "Battery life: Up to 30 hours",
                "Bluetooth: 5.0", "Weight: 254 g", "Charging: USB-C"),
            New(Audio, "Bose QuietComfort 45", 249m, 0, "bose-qc45.jpg",
                "Light and comfortable wireless headphones with noise cancelling for long listening.",
                "Type: Over-ear, wireless", "Noise cancelling: Yes", "Battery life: Up to 24 hours",
                "Bluetooth: 5.1", "Charging: USB-C"),
            New(Audio, "Apple AirPods Pro (2nd generation)", 229m, 28, "airpods-pro-2.jpg",
                "Small in-ear headphones with noise cancelling, made to work smoothly with Apple devices.",
                "Type: In-ear, wireless", "Noise cancelling: Yes", "Battery life: Up to 6 hours, up to 30 hours with case",
                "Chip: Apple H2", "Weight: 5.3 g per earbud"),
            New(Audio, "JBL Flip 5 Bluetooth Speaker", 89m, 33, "jbl-flip-5.jpg",
                "A portable waterproof speaker for the beach, the garden or the shower.",
                "Type: Portable speaker, wireless", "Battery life: Up to 12 hours", "Bluetooth: 4.2",
                "Water resistance: IPX7", "Output power: 20 W", "Weight: 540 g"),
            New(Audio, "Sennheiser HD 600", 299m, 4, "sennheiser-hd-600.jpg",
                "Classic open-back wired headphones for careful music listening at home.",
                "Type: Over-ear, wired, open-back", "Noise cancelling: No", "Impedance: 300 ohm",
                "Weight: 260 g without cable", "Cable: Detachable"),
            New(Audio, "Audio-Technica ATH-M50x", 149m, 13, "ath-m50x.jpg",
                "Closed-back studio headphones that fold for travel, popular for mixing and recording.",
                "Type: Over-ear, wired, closed-back", "Noise cancelling: No", "Driver size: 45 mm",
                "Impedance: 38 ohm", "Weight: 285 g without cable", "Cable: Detachable"),

            // ----- Tablets & E-readers -----
            New(Tablets, "Apple iPad (10th generation)", 349m, 22, "ipad-10.jpg",
                "A colorful all-purpose tablet for reading, video calls, drawing and streaming.",
                "Processor: Apple A14 Bionic", "Storage: 64 GB", "Screen: 10.9-inch, 2360 x 1640",
                "Main camera: 12 MP", "Weight: 477 g", "Connector: USB-C"),
            New(Tablets, "Apple iPad Air (5th generation)", 499m, 8, "ipad-air-5.jpg",
                "A light, fast tablet with the M1 chip, suitable for drawing and photo editing.",
                "Processor: Apple M1", "RAM: 8 GB", "Storage: 64 GB",
                "Screen: 10.9-inch, 2360 x 1640", "Weight: 461 g", "Connector: USB-C"),
            New(Tablets, "Samsung Galaxy Tab S9", 699m, 9, "galaxy-tab-s9.jpg",
                "A water-resistant Android tablet with an AMOLED screen and a pen in the box.",
                "Processor: Qualcomm Snapdragon 8 Gen 2", "RAM: 8 GB", "Storage: 128 GB",
                "Screen: 11-inch AMOLED, 2560 x 1600, 120 Hz", "Battery: 8400 mAh", "Weight: 498 g",
                "Water resistance: IP68", "Pen: S Pen included"),
            New(Tablets, "Amazon Kindle Paperwhite (11th generation)", 139m, 26, "kindle-paperwhite.jpg",
                "An e-reader with a paper-like, glare-free screen and an adjustable warm light.",
                "Storage: 8 GB", "Screen: 6.8-inch E Ink, 300 ppi", "Battery life: Up to 10 weeks",
                "Weight: 205 g", "Water resistance: IPX8", "Connector: USB-C"),
            New(Tablets, "Microsoft Surface Pro 9", 899m, 6, "surface-pro-9.jpg",
                "A Windows tablet with a built-in stand. The keyboard cover is sold separately.",
                "Processor: Intel Core i5-1235U", "RAM: 8 GB", "Storage: 256 GB SSD",
                "Screen: 13-inch, 2880 x 1920, 120 Hz", "Weight: 879 g", "Ports: 2 x Thunderbolt 4",
                "Operating system: Windows 11 Home"),

            // ----- Accessories -----
            New(Accessories, "Logitech MX Master 3 Mouse", 99m, 24, "mx-master-3.jpg",
                "A comfortable wireless mouse with a fast metal scroll wheel for long working days.",
                "Connection: Bluetooth or USB receiver", "Sensor: Up to 4000 DPI", "Buttons: 7",
                "Battery life: Up to 70 days", "Weight: 141 g", "Charging: USB-C"),
            New(Accessories, "Logitech K380 Keyboard", 39m, 40, "logitech-k380.jpg",
                "A small, quiet keyboard that switches between a computer, a tablet and a phone.",
                "Connection: Bluetooth", "Paired devices: Up to 3", "Batteries: 2 x AAA",
                "Battery life: Up to 2 years", "Weight: 423 g"),
            New(Accessories, "Keychron K2 Mechanical Keyboard", 79m, 1, "keychron-k2.jpg",
                "A compact mechanical keyboard that works with macOS and Windows.",
                "Connection: Bluetooth 5.1 or USB-C cable", "Layout: 75%, 84 keys", "Battery: 4000 mAh",
                "Paired devices: Up to 3", "Compatibility: macOS and Windows"),
            New(Accessories, "Samsung T7 Portable SSD 1 TB", 109m, 19, "samsung-t7.jpg",
                "A pocket-sized external drive for quick backups and moving large files.",
                "Capacity: 1 TB", "Read speed: Up to 1050 MB/s", "Write speed: Up to 1000 MB/s",
                "Interface: USB 3.2 Gen 2", "Weight: 58 g", "Encryption: AES 256-bit"),
            New(Accessories, "Raspberry Pi 4 Model B (4 GB)", 55m, 15, "raspberry-pi-4.jpg",
                "A credit-card-sized computer for learning programming, electronics and home servers.",
                "Processor: Broadcom BCM2711, quad-core Cortex-A72", "RAM: 4 GB",
                "Video output: 2 x micro-HDMI, up to 4K", "USB ports: 2 x USB 3.0, 2 x USB 2.0",
                "Network: Gigabit Ethernet, Wi-Fi, Bluetooth 5.0", "Power: USB-C, 5 V / 3 A"),
            New(Accessories, "Logitech C920 HD Pro Webcam", 69m, 23, "logitech-c920.jpg",
                "A reliable webcam for online lessons and meetings, with automatic focus.",
                "Video: 1080p at 30 fps", "Field of view: 78 degrees", "Focus: Automatic",
                "Microphone: Built-in, stereo", "Connection: USB-A"),
            New(Accessories, "Xbox Wireless Controller", 59m, 27, "xbox-controller.jpg",
                "A comfortable game controller for Xbox, Windows computers and phones.",
                "Connection: Xbox Wireless, Bluetooth or USB-C cable", "Batteries: 2 x AA",
                "Battery life: Up to 40 hours", "Headphone jack: 3.5 mm",
                "Compatibility: Xbox Series X|S, Xbox One, Windows, Android, iOS"),

            // ----- Added later, with three new categories -----
            New(Accessories, "Apple Magic Mouse", 79m, 18, "magic-mouse.jpg",
                "A slim wireless mouse with a touch surface for scrolling and swiping.",
                "Connection: Bluetooth", "Surface: Multi-Touch", "Battery: Built-in, rechargeable",
                "Charging: Lightning", "Weight: 99 g", "Compatibility: macOS and iPadOS"),
            New(Accessories, "Apple Magic Keyboard", 99m, 14, "magic-keyboard.jpg",
                "A thin wireless keyboard with quiet keys that matches any Apple desk.",
                "Connection: Bluetooth", "Battery: Built-in, rechargeable", "Charging: Lightning",
                "Number pad: No", "Compatibility: macOS, iPadOS and iOS"),
            New(Phones, "Samsung Galaxy Z Flip5", 899m, 8, "galaxy-z-flip5.jpg",
                "A phone that folds in half and shows messages on its large cover screen.",
                "Processor: Qualcomm Snapdragon 8 Gen 2", "RAM: 8 GB", "Storage: 256 GB",
                "Screen: 6.7-inch foldable AMOLED, 2640 x 1080, 120 Hz", "Cover screen: 3.4-inch",
                "Battery: 3700 mAh", "Weight: 187 g"),
            New(Audio, "Apple AirPods Max", 549m, 9, "airpods-max.jpg",
                "Premium over-ear headphones with aluminum ear cups and a soft mesh headband.",
                "Type: Over-ear, wireless", "Noise cancelling: Yes", "Battery life: Up to 20 hours",
                "Chip: Apple H1", "Weight: 384.8 g"),
            New(Watches, "Samsung Galaxy Watch6 (44 mm)", 299m, 16, "galaxy-watch-6.jpg",
                "A round smartwatch for sport, sleep and messages, made for Android phones.",
                "Processor: Exynos W930", "RAM: 2 GB", "Storage: 16 GB", "Screen: 1.5-inch AMOLED, 480 x 480",
                "Battery: 425 mAh", "Water resistance: 5 ATM, IP68", "Weight: 33.3 g",
                "Compatibility: Android"),
            New(Watches, "Apple Watch Series 8 (45 mm)", 399m, 12, "apple-watch-8.jpg",
                "A smartwatch with an always-on screen, health sensors and crash detection.",
                "Chip: Apple S8", "Case: 45 mm", "Battery life: Up to 18 hours",
                "Water resistance: 50 m", "Sensors: Heart rate, ECG, temperature", "Compatibility: iPhone"),
            New(Watches, "Apple Watch Ultra 2", 799m, 5, "apple-watch-ultra.jpg",
                "A strong titanium watch for hiking, diving and long training days.",
                "Chip: Apple S9", "Case: 49 mm titanium", "Battery life: Up to 36 hours",
                "Water resistance: 100 m", "Weight: 61.4 g", "Compatibility: iPhone"),
            New(Cameras, "Canon EOS R50 (with 18-45 mm lens)", 679m, 11, "canon-eos-r50.jpg",
                "A small, easy camera for a first step from phone photos to real photography.",
                "Sensor: 24.2 MP APS-C", "Video: 4K at 30 fps", "Screen: 3-inch, turning touchscreen",
                "Lens mount: Canon RF", "Lens: RF-S 18-45 mm included", "Weight: 375 g without lens"),
            New(Cameras, "Canon EOS R8 (body only)", 1499m, 4, "canon-eos-r8.jpg",
                "A light full-frame camera for portraits, travel and video.",
                "Sensor: 24.2 MP full-frame", "Video: 4K at 60 fps", "Screen: 3-inch, turning touchscreen",
                "Lens mount: Canon RF", "Lens: Not included", "Weight: 461 g"),
            New(Cameras, "Nikon Z fc (body only)", 859m, 7, "nikon-z-fc.jpg",
                "A modern camera with the metal dials and the look of a classic film camera.",
                "Sensor: 20.9 MP APS-C", "Video: 4K at 30 fps", "Screen: 3-inch, turning touchscreen",
                "Lens mount: Nikon Z", "Lens: Not included", "Weight: 445 g"),
            New(Cameras, "Sony Alpha 7 IV (body only)", 2499m, 3, "sony-a7-iv.jpg",
                "A full-frame camera for serious photo and video work.",
                "Sensor: 33 MP full-frame", "Video: 4K at 60 fps", "Stabilization: 5-axis, in the body",
                "Lens mount: Sony E", "Lens: Not included", "Weight: 658 g"),
            New(Gaming, "Nintendo Switch Lite", 199m, 22, "nintendo-switch-lite.jpg",
                "A small handheld console for playing on the bus, on the sofa or on holiday.",
                "Screen: 5.5-inch LCD, 1280 x 720", "Storage: 32 GB, microSD card slot",
                "Battery life: About 3 to 7 hours", "TV output: No", "Weight: 275 g", "Charging: USB-C"),
            New(Gaming, "Nintendo Switch Pro Controller", 69m, 19, "switch-pro-controller.jpg",
                "A full-size controller for long evenings with the Nintendo Switch.",
                "Connection: Bluetooth or USB-C cable", "Battery life: Up to 40 hours", "Motion control: Yes",
                "Weight: 246 g", "Compatibility: Nintendo Switch"),
            New(Gaming, "Sony DualSense Wireless Controller", 69m, 26, "dualsense.jpg",
                "The PlayStation 5 controller, with fine vibration and triggers that push back.",
                "Connection: Bluetooth or USB-C cable", "Battery: 1560 mAh, built-in",
                "Vibration: Haptic feedback, adaptive triggers", "Headphone jack: 3.5 mm", "Weight: 280 g"),
            New(Gaming, "Xbox Series S 512 GB", 299m, 13, "xbox-series-s.jpg",
                "A compact console for digital games, small enough for any shelf.",
                "Processor: 8-core AMD Zen 2", "RAM: 10 GB", "Storage: 512 GB SSD",
                "Video output: HDMI 2.1", "Disc drive: No", "Weight: 1.93 kg"),
            New(Gaming, "Xbox Series X 1 TB", 499m, 6, "xbox-series-x.jpg",
                "A powerful console for smooth 4K games, with a disc drive.",
                "Processor: 8-core AMD Zen 2", "RAM: 16 GB", "Storage: 1 TB SSD",
                "Video output: HDMI 2.1, up to 4K at 120 Hz", "Disc drive: Yes", "Weight: 4.45 kg"),
            New(Gaming, "Sony PlayStation 5 Slim 1 TB", 499m, 10, "playstation-5.jpg",
                "The slimmer PlayStation 5, with very short loading times and a disc drive.",
                "Processor: 8-core AMD Zen 2", "RAM: 16 GB", "Storage: 1 TB SSD",
                "Video output: HDMI 2.1, up to 4K at 120 Hz", "Disc drive: Yes", "Weight: 3.2 kg"),
            New(Cameras, "Fujifilm X-T5 (body only)", 1699m, 6, "fujifilm-x-t5.jpg",
                "A beautiful camera with real dials, very detailed pictures and lovely colors.",
                "Sensor: 40.2 MP APS-C", "Video: 6.2K at 30 fps", "Stabilization: 5-axis, in the body",
                "Lens mount: Fujifilm X", "Lens: Not included", "Weight: 557 g with battery")
        };

        // One hidden product, to demonstrate that shoppers cannot see it.
        products.Single(p => p.Name == "Nothing Phone (1)").IsHidden = true;

        return products;
    }
}
