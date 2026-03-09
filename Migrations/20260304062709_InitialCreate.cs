using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OtoparkYonetim.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "otopark");

            migrationBuilder.CreateTable(
                name: "musteriler",
                schema: "otopark",
                columns: table => new
                {
                    useridx = table.Column<string>(type: "text", nullable: false),
                    ad = table.Column<string>(type: "text", nullable: false),
                    soyad = table.Column<string>(type: "text", nullable: false),
                    plaka = table.Column<string>(type: "text", nullable: false),
                    eposta = table.Column<string>(type: "text", nullable: false),
                    sifre = table.Column<string>(type: "text", nullable: false),
                    salt = table.Column<string>(type: "text", nullable: false),
                    silindi = table.Column<bool>(type: "boolean", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_musteriler", x => x.useridx);
                });

            migrationBuilder.CreateTable(
                name: "otoparklar",
                schema: "otopark",
                columns: table => new
                {
                    otoparkid = table.Column<string>(type: "text", nullable: false),
                    otoparkad = table.Column<string>(type: "text", nullable: false),
                    sahibi = table.Column<string>(type: "text", nullable: false),
                    eposta = table.Column<string>(type: "text", nullable: false),
                    lat = table.Column<string>(type: "text", nullable: false),
                    lng = table.Column<string>(type: "text", nullable: false),
                    yersayisi = table.Column<int>(type: "integer", nullable: false),
                    fiyat = table.Column<decimal>(type: "numeric", nullable: false),
                    ilce = table.Column<string>(type: "text", nullable: false),
                    mahalle = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_otoparklar", x => x.otoparkid);
                });

            migrationBuilder.CreateTable(
                name: "yerleri",
                schema: "otopark",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    otoparkid = table.Column<string>(type: "text", nullable: false),
                    sirano = table.Column<string>(type: "text", nullable: false),
                    plaka = table.Column<string>(type: "text", nullable: false),
                    bassaat = table.Column<string>(type: "text", nullable: false),
                    bitsaat = table.Column<string>(type: "text", nullable: false),
                    bastarih = table.Column<string>(type: "text", nullable: false),
                    bittarih = table.Column<string>(type: "text", nullable: false),
                    dolu = table.Column<string>(type: "text", nullable: false),
                    odendi = table.Column<string>(type: "text", nullable: false),
                    silindi = table.Column<string>(type: "text", nullable: false),
                    useridx = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_yerleri", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "musteriler",
                schema: "otopark");

            migrationBuilder.DropTable(
                name: "otoparklar",
                schema: "otopark");

            migrationBuilder.DropTable(
                name: "yerleri",
                schema: "otopark");
        }
    }
}
