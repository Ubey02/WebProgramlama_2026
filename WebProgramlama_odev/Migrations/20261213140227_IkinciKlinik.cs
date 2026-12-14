using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace WebProgramlama_odev.Migrations
{
    /// <inheritdoc />
    public partial class IkinciKlinik : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "AspNetUserTokens",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<string>(
                name: "LoginProvider",
                table: "AspNetUserTokens",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<string>(
                name: "ProviderKey",
                table: "AspNetUserLogins",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<string>(
                name: "LoginProvider",
                table: "AspNetUserLogins",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128);

            migrationBuilder.UpdateData(
                table: "Klinikler",
                keyColumn: "Id",
                keyValue: 1,
                column: "Ad",
                value: "Pati Veteriner – Serdivan");

            migrationBuilder.InsertData(
                table: "Klinikler",
                columns: new[] { "Id", "Ad", "Adres", "Telefon" },
                values: new object[] { 2, "Pati Veteriner – Adapazarı", "Adapazarı / Sakarya", "0264 555 11 11" });

            migrationBuilder.InsertData(
                table: "Hizmetler",
                columns: new[] { "Id", "Aciklama", "Ad", "KlinikId", "SureDakika", "Ucret" },
                values: new object[,]
                {
                    { 7, "Genel sağlık kontrolü", "Genel Muayene", 2, 30, 700m },
                    { 8, "Aşı bedeli hariç uygulama ücreti", "Aşı Uygulaması", 2, 15, 450m },
                    { 9, "Tüy kesimi, tırnak, kulak temizliği", "Tıraş ve Bakım", 2, 45, 850m },
                    { 10, "Tedavi sonrası kontrol", "Kontrol Muayenesi", 2, 20, 350m }
                });

            migrationBuilder.InsertData(
                table: "KlinikCalismaSaatleri",
                columns: new[] { "Id", "Acilis", "Gun", "Kapanis", "KlinikId" },
                values: new object[,]
                {
                    { 7, new TimeSpan(0, 8, 30, 0, 0), 1, new TimeSpan(0, 17, 30, 0, 0), 2 },
                    { 8, new TimeSpan(0, 8, 30, 0, 0), 2, new TimeSpan(0, 17, 30, 0, 0), 2 },
                    { 9, new TimeSpan(0, 8, 30, 0, 0), 3, new TimeSpan(0, 17, 30, 0, 0), 2 },
                    { 10, new TimeSpan(0, 8, 30, 0, 0), 4, new TimeSpan(0, 17, 30, 0, 0), 2 },
                    { 11, new TimeSpan(0, 8, 30, 0, 0), 5, new TimeSpan(0, 17, 30, 0, 0), 2 },
                    { 12, new TimeSpan(0, 10, 0, 0, 0), 6, new TimeSpan(0, 14, 0, 0, 0), 2 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "KlinikCalismaSaatleri",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "KlinikCalismaSaatleri",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "KlinikCalismaSaatleri",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "KlinikCalismaSaatleri",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "KlinikCalismaSaatleri",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "KlinikCalismaSaatleri",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "Klinikler",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "AspNetUserTokens",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "LoginProvider",
                table: "AspNetUserTokens",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "ProviderKey",
                table: "AspNetUserLogins",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "LoginProvider",
                table: "AspNetUserLogins",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.UpdateData(
                table: "Klinikler",
                keyColumn: "Id",
                keyValue: 1,
                column: "Ad",
                value: "Pati Veteriner Kliniği");
        }
    }
}
