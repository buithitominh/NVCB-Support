using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NVCBManagement.Migrations
{
    /// <inheritdoc />
    public partial class HSNV_CompositePK : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CHUCVU",
                columns: table => new
                {
                    IDCHUCVU = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TENCHUCVU = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CHUCVU", x => x.IDCHUCVU);
                });

            migrationBuilder.CreateTable(
                name: "DOI",
                columns: table => new
                {
                    IDDOI = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TENDOI = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DOI", x => x.IDDOI);
                });

            migrationBuilder.CreateTable(
                name: "LICHSUHSNV",
                columns: table => new
                {
                    IDLICHSU = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SODK = table.Column<int>(type: "int", nullable: false),
                    TAP = table.Column<int>(type: "int", nullable: false),
                    NGAY = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LICHSU = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LICHSUHSNV", x => x.IDLICHSU);
                });

            migrationBuilder.CreateTable(
                name: "LOAIHS",
                columns: table => new
                {
                    IDLOAIHS = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TENLOAI = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LOAIHS", x => x.IDLOAIHS);
                });

            migrationBuilder.CreateTable(
                name: "TINHTRANGHOSO",
                columns: table => new
                {
                    IDTINHTRANG = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TINHTRANG = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TINHTRANGHOSO", x => x.IDTINHTRANG);
                });

            migrationBuilder.CreateTable(
                name: "TUHS",
                columns: table => new
                {
                    IDTUHOSO = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TENTUHS = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TUHS", x => x.IDTUHOSO);
                });

            migrationBuilder.CreateTable(
                name: "UrlMappings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    RealPath = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Clicks = table.Column<int>(type: "int", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UrlMappings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "USER_LOGIN",
                columns: table => new
                {
                    USERNAME = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    PASSSWORD = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PERMISSION = table.Column<int>(type: "int", nullable: false),
                    IsPasswordHashed = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_USER_LOGIN", x => x.USERNAME);
                });

            migrationBuilder.CreateTable(
                name: "CBCS",
                columns: table => new
                {
                    IDCBCS = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IDDOI = table.Column<int>(type: "int", nullable: false),
                    IDCHUCVU = table.Column<int>(type: "int", nullable: false),
                    HOTEN = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CBCS", x => x.IDCBCS);
                    table.ForeignKey(
                        name: "FK_CBCS_CHUCVU_IDCHUCVU",
                        column: x => x.IDCHUCVU,
                        principalTable: "CHUCVU",
                        principalColumn: "IDCHUCVU",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CBCS_DOI_IDDOI",
                        column: x => x.IDDOI,
                        principalTable: "DOI",
                        principalColumn: "IDDOI",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HSNV",
                columns: table => new
                {
                    SODK = table.Column<int>(type: "int", nullable: false),
                    NAMDK = table.Column<int>(type: "int", nullable: false),
                    IDLOAIHS = table.Column<int>(type: "int", nullable: false),
                    NGAYLAP = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IDCBCS = table.Column<int>(type: "int", nullable: false),
                    NOIDUNG = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IDDOI = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HSNV", x => new { x.SODK, x.NAMDK, x.IDLOAIHS });
                    table.UniqueConstraint("AK_HSNV_SODK_NAMDK", x => new { x.SODK, x.NAMDK });
                    table.ForeignKey(
                        name: "FK_HSNV_CBCS_IDCBCS",
                        column: x => x.IDCBCS,
                        principalTable: "CBCS",
                        principalColumn: "IDCBCS",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HSNV_DOI_IDDOI",
                        column: x => x.IDDOI,
                        principalTable: "DOI",
                        principalColumn: "IDDOI",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HSNV_LOAIHS_IDLOAIHS",
                        column: x => x.IDLOAIHS,
                        principalTable: "LOAIHS",
                        principalColumn: "IDLOAIHS",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HSNVDetails",
                columns: table => new
                {
                    SODK = table.Column<int>(type: "int", nullable: false),
                    NAMDK = table.Column<int>(type: "int", nullable: false),
                    TAP = table.Column<int>(type: "int", nullable: false),
                    NGAYLAP = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SOLUU = table.Column<int>(type: "int", nullable: true),
                    NAMLUU = table.Column<int>(type: "int", nullable: true),
                    NGAYKETTHUC = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NGAYNOPLUU = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IDCBCS = table.Column<int>(type: "int", nullable: true),
                    NOIDUNG = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IDDOI = table.Column<int>(type: "int", nullable: true),
                    IDTINHTRANG = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HSNVDetails", x => new { x.SODK, x.NAMDK, x.TAP });
                    table.ForeignKey(
                        name: "FK_HSNVDETAILS_HSNV",
                        columns: x => new { x.SODK, x.NAMDK },
                        principalTable: "HSNV",
                        principalColumns: new[] { "SODK", "NAMDK" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HSNVDetails_CBCS_IDCBCS",
                        column: x => x.IDCBCS,
                        principalTable: "CBCS",
                        principalColumn: "IDCBCS",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HSNVDetails_DOI_IDDOI",
                        column: x => x.IDDOI,
                        principalTable: "DOI",
                        principalColumn: "IDDOI",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HSNVDetails_TINHTRANGHOSO_IDTINHTRANG",
                        column: x => x.IDTINHTRANG,
                        principalTable: "TINHTRANGHOSO",
                        principalColumn: "IDTINHTRANG",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CBCS_IDCHUCVU",
                table: "CBCS",
                column: "IDCHUCVU");

            migrationBuilder.CreateIndex(
                name: "IX_CBCS_IDDOI",
                table: "CBCS",
                column: "IDDOI");

            migrationBuilder.CreateIndex(
                name: "IX_HSNV_IDCBCS",
                table: "HSNV",
                column: "IDCBCS");

            migrationBuilder.CreateIndex(
                name: "IX_HSNV_IDDOI",
                table: "HSNV",
                column: "IDDOI");

            migrationBuilder.CreateIndex(
                name: "IX_HSNV_IDLOAIHS",
                table: "HSNV",
                column: "IDLOAIHS");

            migrationBuilder.CreateIndex(
                name: "IX_HSNVDetails_IDCBCS",
                table: "HSNVDetails",
                column: "IDCBCS");

            migrationBuilder.CreateIndex(
                name: "IX_HSNVDetails_IDDOI",
                table: "HSNVDetails",
                column: "IDDOI");

            migrationBuilder.CreateIndex(
                name: "IX_HSNVDetails_IDTINHTRANG",
                table: "HSNVDetails",
                column: "IDTINHTRANG");

            migrationBuilder.CreateIndex(
                name: "IX_UrlMappings_Code",
                table: "UrlMappings",
                column: "Code",
                unique: true);

            // Đổi PK HSNV -> (SODK, NAMDK, IDLOAIHS)
            migrationBuilder.DropPrimaryKey(
                name: "PK_HSNV",
                table: "HSNV");

            migrationBuilder.AddPrimaryKey(
                name: "PK_HSNV",
                table: "HSNV",
                columns: new[] { "SODK", "NAMDK", "IDLOAIHS" });

            // Thêm Alternate Key (Unique) để Details FK vào
            migrationBuilder.AddUniqueConstraint(
                name: "AK_HSNV_SODK_NAMDK",
                table: "HSNV",
                columns: new[] { "SODK", "NAMDK" });

            // Cập nhật FK từ Details -> HSNV (theo AK)
            migrationBuilder.DropForeignKey(
                name: "FK_HSNVDetails_HSNV",      // đổi đúng tên hiện có nếu khác
                table: "HSNVDetails");

            migrationBuilder.AddForeignKey(
                name: "FK_HSNVDetails_HSNV",
                table: "HSNVDetails",
                columns: new[] { "SODK", "NAMDK" },
                principalTable: "HSNV",
                principalColumns: new[] { "SODK", "NAMDK" },   // trỏ vào AK
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HSNVDetails");

            migrationBuilder.DropTable(
                name: "LICHSUHSNV");

            migrationBuilder.DropTable(
                name: "TUHS");

            migrationBuilder.DropTable(
                name: "UrlMappings");

            migrationBuilder.DropTable(
                name: "USER_LOGIN");

            migrationBuilder.DropTable(
                name: "HSNV");

            migrationBuilder.DropTable(
                name: "TINHTRANGHOSO");

            migrationBuilder.DropTable(
                name: "CBCS");

            migrationBuilder.DropTable(
                name: "LOAIHS");

            migrationBuilder.DropTable(
                name: "CHUCVU");

            migrationBuilder.DropTable(
                name: "DOI");

            // Bỏ FK theo AK
            migrationBuilder.DropForeignKey(
                name: "FK_HSNVDetails_HSNV",
                table: "HSNVDetails");

            // Bỏ AK
            migrationBuilder.DropUniqueConstraint(
                name: "AK_HSNV_SODK_NAMDK",
                table: "HSNV");

            // Đổi PK HSNV về (SODK) — nếu trước đây là (SODK,NAMDK) thì sửa lại cho phù hợp
            migrationBuilder.DropPrimaryKey(
                name: "PK_HSNV",
                table: "HSNV");

            migrationBuilder.AddPrimaryKey(
                name: "PK_HSNV",
                table: "HSNV",
                column: "SODK");

            // Khôi phục FK Details -> HSNV theo PK cũ (tuỳ dự án trước đây)
            migrationBuilder.AddForeignKey(
                name: "FK_HSNVDetails_HSNV",
                table: "HSNVDetails",
                columns: new[] { "SODK", "NAMDK" },           // chỉnh tuỳ PK cũ
                principalTable: "HSNV",
                principalColumns: new[] { "SODK", "NAMDK" },
                onDelete: ReferentialAction.Cascade);
        }
    }
}
