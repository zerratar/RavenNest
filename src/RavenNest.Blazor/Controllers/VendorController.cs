using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using RavenNest.Blazor.Services;

namespace RavenNest.Controllers
{
    /// <summary>
    ///     The vendor's stock and prices, public and without an account, like api/Marketplace
    ///     (abrokecube on Discord, 2026-12-09). The same numbers the /vendor page shows.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class VendorController : ControllerBase
    {
        private readonly ItemService itemService;

        public VendorController(ItemService itemService)
        {
            this.itemService = itemService;
        }

        /// <summary>Everything the vendor has in stock: what it charges, what it pays and what players pay each other.</summary>
        [HttpGet]
        public async Task<IReadOnlyList<VendorStockItem>> Get()
        {
            var records = await itemService.GetVendorItemsAsync();
            return records
                .Select(x => new VendorStockItem
                {
                    ItemId = x.Item.Id,
                    Name = x.Item.Name,
                    Type = ((RavenNest.Models.ItemType)x.Item.Type).ToString(),
                    Category = ((RavenNest.Models.ItemCategory)x.Item.Category).ToString(),
                    Enchantment = string.IsNullOrEmpty(x.VendorItem.Enchantment) ? null : x.VendorItem.Enchantment,
                    Stock = x.VendorItem.Stock,
                    BuyPrice = x.BuyFromVendorPrice,
                    SellPrice = x.SellToVendorPrice,
                    MarketPrice = x.MarketPrice?.Median,
                    MarketSales = x.MarketPrice?.Sample ?? 0,
                })
                .OrderBy(x => x.Name)
                .ToList();
        }
    }

    public class VendorStockItem
    {
        public Guid ItemId { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public string Category { get; set; }
        /// <summary>The enchantment on the vendor's copies, if any (one row per enchantment).</summary>
        public string Enchantment { get; set; }
        public long Stock { get; set; }
        /// <summary>What a player pays the vendor for one.</summary>
        public long BuyPrice { get; set; }
        /// <summary>What the vendor pays a player for one.</summary>
        public long SellPrice { get; set; }
        /// <summary>The median price players paid each other lately; null when there is too little trading to say.</summary>
        public long? MarketPrice { get; set; }
        public int MarketSales { get; set; }
    }
}
