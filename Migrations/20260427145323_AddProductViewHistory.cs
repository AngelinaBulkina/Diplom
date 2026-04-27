using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PetShop.Migrations
{
    /// <inheritdoc />
    public partial class AddProductViewHistory : Migration
    {
        /// <inheritdoc />
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Пропускаем, так как эти колонки уже добавлены ранее
            // migrationBuilder.AddColumn<decimal>(
            //     name: "DiscountAmount",
            //     table: "Orders",
            //     type: "decimal(18,2)",
            //     nullable: false,
            //     defaultValue: 0m);

            // migrationBuilder.AddColumn<int>(
            //     name: "PromoCodeId",
            //     table: "Orders",
            //     type: "int",
            //     nullable: true);

            migrationBuilder.CreateTable(
                name: "ProductViewHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    ViewedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductViewHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductViewHistories_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "ProductID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductViewHistories_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.Cascade);
                });

            // Пропускаем создание PromoCodes, так как таблица уже существует
            // migrationBuilder.CreateTable(
            //     name: "PromoCodes",
            //     columns: table => new
            //     {
            //         Id = table.Column<int>(type: "int", nullable: false)
            //             .Annotation("SqlServer:Identity", "1, 1"),
            //         Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
            //         DiscountPercent = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
            //         IsActive = table.Column<bool>(type: "bit", nullable: false),
            //         CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            //     },
            //     constraints: table =>
            //     {
            //         table.PrimaryKey("PK_PromoCodes", x => x.Id);
            //     });

            // Пропускаем создание индексов для Orders (если они уже есть)
            // migrationBuilder.CreateIndex(
            //     name: "IX_Orders_PromoCodeId",
            //     table: "Orders",
            //     column: "PromoCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductViewHistories_ProductId",
                table: "ProductViewHistories",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductViewHistories_UserId",
                table: "ProductViewHistories",
                column: "UserId");

            // Пропускаем добавление внешнего ключа (если уже есть)
            // migrationBuilder.AddForeignKey(
            //     name: "FK_Orders_PromoCodes_PromoCodeId",
            //     table: "Orders",
            //     column: "PromoCodeId",
            //     principalTable: "PromoCodes",
            //     principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Orders_PromoCodes_PromoCodeId",
                table: "Orders");

            migrationBuilder.DropTable(
                name: "ProductViewHistories");

            migrationBuilder.DropTable(
                name: "PromoCodes");

            migrationBuilder.DropIndex(
                name: "IX_Orders_PromoCodeId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DiscountAmount",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "PromoCodeId",
                table: "Orders");
        }
    }
}
