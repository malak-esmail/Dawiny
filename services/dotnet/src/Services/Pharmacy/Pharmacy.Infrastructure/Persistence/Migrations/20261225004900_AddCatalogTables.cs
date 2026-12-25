using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Pharmacy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "product_categories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NameEn = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    NameAr = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Slug = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ImageUrl = table.Column<string>(type: "text", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_categories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "store_products",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    CoreCatalogItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    NameEn = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    DescriptionEn = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DescriptionAr = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    BrandName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ProductType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Barcode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DefaultPrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Rating = table.Column<decimal>(type: "numeric(3,2)", precision: 3, scale: 2, nullable: false),
                    ReviewsCount = table.Column<int>(type: "integer", nullable: false),
                    ImageUrl = table.Column<string>(type: "text", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsFeatured = table.Column<bool>(type: "boolean", nullable: false),
                    DisplayRank = table.Column<int>(type: "integer", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_store_products", x => x.Id);
                    table.ForeignKey(
                        name: "FK_store_products_product_categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "product_categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "product_categories",
                columns: new[] { "Id", "CreatedAt", "DeletedAt", "ImageUrl", "IsActive", "IsDeleted", "NameAr", "NameEn", "Slug", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000000101"), new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, false, "الأدوية", "Medicines", "medicines", new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("00000000-0000-0000-0000-000000000102"), new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, false, "فيتامينات ومكملات", "Vitamins & Supplements", "vitamins-supplements", new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("00000000-0000-0000-0000-000000000103"), new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, false, "مسكنات", "Pain Relief", "pain-relief", new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("00000000-0000-0000-0000-000000000104"), new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, false, "إسعافات أولية", "First Aid", "first-aid", new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("00000000-0000-0000-0000-000000000105"), new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, false, "العناية بالبشرة", "Skin Care", "skin-care", new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("00000000-0000-0000-0000-000000000106"), new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, false, "العناية بالأسنان والفم", "Oral & Dental Care", "oral-care", new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("00000000-0000-0000-0000-000000000107"), new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, false, "العناية بالأم والطفل", "Baby & Mother Care", "baby-mother-care", new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("00000000-0000-0000-0000-000000000108"), new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, false, "أجهزة ومستلزمات طبية", "Medical Devices", "medical-devices", new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("00000000-0000-0000-0000-000000000109"), new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, false, "أخرى", "Other", "other", new DateTime(2026, 12, 25, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_product_categories_Slug",
                table: "product_categories",
                column: "Slug",
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_store_products_Barcode",
                table: "store_products",
                column: "Barcode",
                unique: true,
                filter: "\"Barcode\" IS NOT NULL AND \"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_store_products_CategoryId",
                table: "store_products",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_store_products_CoreCatalogItemId",
                table: "store_products",
                column: "CoreCatalogItemId");

            migrationBuilder.CreateIndex(
                name: "IX_store_products_IsFeatured_DisplayRank",
                table: "store_products",
                columns: new[] { "IsFeatured", "DisplayRank" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "store_products");

            migrationBuilder.DropTable(
                name: "product_categories");
        }
    }
}
