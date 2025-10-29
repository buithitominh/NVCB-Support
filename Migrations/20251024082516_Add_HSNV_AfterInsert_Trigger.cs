using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NVCBManagement.Migrations
{
    /// <inheritdoc />
    public partial class Add_HSNV_AfterInsert_Trigger : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                                CREATE TRIGGER IF NOT EXISTS trg_hsnv_after_insert
                                AFTER INSERT ON HSNV
                                FOR EACH ROW
                                BEGIN
                                  INSERT INTO HSNVDetails
                                    (SODK, NAMDK, SOLUU, NAMLUU, TAP, NGAYLAP, IDCBCS, NOIDUNG, IDDOI, IDTINHTRANG)
                                  SELECT
                                    NEW.SODK, NEW.NAMDK, 0, 0, 1, NEW.NGAYLAP, NEW.IDCBCS,
                                    CASE
                                      WHEN EXISTS (SELECT 1 FROM LoaiHS l
                                                   WHERE l.IDLOAIHS = NEW.IDLOAIHS
                                                     AND UPPER(l.TENLOAI) IN ('CTV','CSBM'))
                                      THEN IFNULL(NEW.NOIDUNG, '') || ' - Tập cá nhân'
                                      ELSE IFNULL(NEW.NOIDUNG, '')
                                    END,
                                    NEW.IDDOI, 1
                                  WHERE NOT EXISTS (
                                    SELECT 1 FROM HSNVDetails d
                                    WHERE d.SODK = NEW.SODK AND d.NAMDK = NEW.NAMDK AND d.TAP = 1
                                  );

                                  INSERT INTO HSNVDetails
                                    (SODK, NAMDK, SOLUU, NAMLUU, TAP, NGAYLAP, IDCBCS, NOIDUNG, IDDOI, IDTINHTRANG)
                                  SELECT
                                    NEW.SODK, NEW.NAMDK, 0, 0, 2, NEW.NGAYLAP, NEW.IDCBCS,
                                    IFNULL(NEW.NOIDUNG, '') || ' - Tập công tác',
                                    NEW.IDDOI, 1
                                  WHERE EXISTS (
                                          SELECT 1 FROM LoaiHS l
                                          WHERE l.IDLOAIHS = NEW.IDLOAIHS
                                            AND UPPER(l.TENLOAI) IN ('CTV','CSBM')
                                        )
                                    AND NOT EXISTS (
                                          SELECT 1 FROM HSNVDetails d
                                          WHERE d.SODK = NEW.SODK AND d.NAMDK = NEW.NAMDK AND d.TAP = 2
                                        );
                                END;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"DROP TRIGGER IF EXISTS trg_hsnv_after_insert;");
        }

    }
}
