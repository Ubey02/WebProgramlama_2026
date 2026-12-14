using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace WebProgramlama_odev.Migrations
{
    /// <inheritdoc />
    public partial class SeedVerileri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Klinikler",
                columns: new[] { "Id", "Ad", "Adres", "Telefon" },
                values: new object[] { 1, "Pati Veteriner Kliniği", "Serdivan / Sakarya", "0264 555 00 00" });

            migrationBuilder.InsertData(
                table: "UzmanlikAlanlari",
                columns: new[] { "Id", "Ad" },
                values: new object[,]
                {
                    { 1, "Küçük Hayvan" },
                    { 2, "Egzotik Hayvan" },
                    { 3, "Cerrahi" },
                    { 4, "Dermatoloji" },
                    { 5, "İç Hastalıkları" }
                });

            migrationBuilder.InsertData(
                table: "Hizmetler",
                columns: new[] { "Id", "Aciklama", "Ad", "KlinikId", "SureDakika", "Ucret" },
                values: new object[,]
                {
                    { 1, "Genel sağlık kontrolü", "Genel Muayene", 1, 30, 750m },
                    { 2, "Aşı bedeli hariç uygulama ücreti", "Aşı Uygulaması", 1, 15, 500m },
                    { 3, "Operasyon ve bakım", "Kısırlaştırma", 1, 90, 4500m },
                    { 4, "Diş taşı temizliği", "Diş Temizliği", 1, 60, 2500m },
                    { 5, "Tüy kesimi, tırnak, kulak temizliği", "Tıraş ve Bakım", 1, 45, 900m },
                    { 6, "Tedavi sonrası kontrol", "Kontrol Muayenesi", 1, 20, 400m }
                });

            migrationBuilder.InsertData(
                table: "KlinikCalismaSaatleri",
                columns: new[] { "Id", "Acilis", "Gun", "Kapanis", "KlinikId" },
                values: new object[,]
                {
                    { 1, new TimeSpan(0, 9, 0, 0, 0), 1, new TimeSpan(0, 18, 0, 0, 0), 1 },
                    { 2, new TimeSpan(0, 9, 0, 0, 0), 2, new TimeSpan(0, 18, 0, 0, 0), 1 },
                    { 3, new TimeSpan(0, 9, 0, 0, 0), 3, new TimeSpan(0, 18, 0, 0, 0), 1 },
                    { 4, new TimeSpan(0, 9, 0, 0, 0), 4, new TimeSpan(0, 18, 0, 0, 0), 1 },
                    { 5, new TimeSpan(0, 9, 0, 0, 0), 5, new TimeSpan(0, 18, 0, 0, 0), 1 },
                    { 6, new TimeSpan(0, 10, 0, 0, 0), 6, new TimeSpan(0, 16, 0, 0, 0), 1 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "KlinikCalismaSaatleri",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "KlinikCalismaSaatleri",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "KlinikCalismaSaatleri",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "KlinikCalismaSaatleri",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "KlinikCalismaSaatleri",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "KlinikCalismaSaatleri",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "UzmanlikAlanlari",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "UzmanlikAlanlari",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "UzmanlikAlanlari",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "UzmanlikAlanlari",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "UzmanlikAlanlari",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Klinikler",
                keyColumn: "Id",
                keyValue: 1);
        }
    }
}
