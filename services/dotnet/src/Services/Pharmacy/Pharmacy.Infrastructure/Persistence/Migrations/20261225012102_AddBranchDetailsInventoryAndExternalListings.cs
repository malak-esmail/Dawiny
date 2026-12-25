using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pharmacy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBranchDetailsInventoryAndExternalListings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DeliveryFee",
                table: "pharmacy_branches",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "pharmacy_branches",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "branch_external_listings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    Provider = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ExternalPlaceId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ExternalUrl = table.Column<string>(type: "text", nullable: true),
                    ExternalRating = table.Column<decimal>(type: "numeric(3,2)", precision: 3, scale: 2, nullable: true),
                    ExternalReviewCount = table.Column<int>(type: "integer", nullable: false),
                    LastSyncedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_external_listings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_branch_external_listings_pharmacy_branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "pharmacy_branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "branch_inventories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductNameSnapshot = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    StockQuantity = table.Column<int>(type: "integer", nullable: false),
                    ReservedQuantity = table.Column<int>(type: "integer", nullable: false),
                    IsAvailable = table.Column<bool>(type: "boolean", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_inventories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_branch_inventories_pharmacy_branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "pharmacy_branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_branch_inventories_store_products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "store_products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_branch_external_listings_BranchId",
                table: "branch_external_listings",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_branch_external_listings_BranchId_Provider",
                table: "branch_external_listings",
                columns: new[] { "BranchId", "Provider" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_branch_inventories_BranchId",
                table: "branch_inventories",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_branch_inventories_BranchId_ProductId",
                table: "branch_inventories",
                columns: new[] { "BranchId", "ProductId" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_branch_inventories_ProductId",
                table: "branch_inventories",
                column: "ProductId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "branch_external_listings");

            migrationBuilder.DropTable(
                name: "branch_inventories");

            migrationBuilder.DropColumn(
                name: "DeliveryFee",
                table: "pharmacy_branches");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "pharmacy_branches");
        }
    }
}
