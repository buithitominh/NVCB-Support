using System.Reflection.Emit;
using Microsoft.EntityFrameworkCore;
using NVCBManagement.Models;

namespace NVCBManagement.Common
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<UserLogin> UserLogins { get; set; }

        public DbSet<ChucVu> Chucvus { get; set; }

        public DbSet<Doi> Dois { get; set; }

        public DbSet<LoaiHS> LoaiHSs { get; set; }

        public DbSet<LichsuHSNV> lichsuHSNVs { get; set; }

        public DbSet<Tinhtranghoso> Tinhtranghosos { get; set; }

        public DbSet<TuHS> TuHS { get; set; }

        public DbSet<HSNV> HSNVs { get; set; }

        public DbSet<HSNVDetails> HSNVDetails { get; set; }

        public DbSet<CBCS> CBCSs { get; set; }

        public DbSet<RefCategory> RefCategories { get; set; } = default!;
        public DbSet<RefItem> RefItems { get; set; } = default!;

        public DbSet<PersonCore> PersonCores { get; set; } = default!;

        public DbSet<PersonUnitHistory> PersonUnitHistories { get; set; } = default!;
        public DbSet<PersonRankHistory> PersonRankHistories { get; set; } = default!;
        public DbSet<PersonTraining> PersonTrainings { get; set; } = default!;
        public DbSet<Document> Documents { get; set; } = default!;

        public DbSet<PersonReward> PersonRewards { get; set; } = default!;
        public DbSet<PersonDiscipline> PersonDisciplines { get; set; } = default!;
        public DbSet<PersonFamily> PersonFamilies { get; set; } = default!;

        public DbSet<Donvi> Donvis { get; set; } = default!;

        public DbSet<PersonWorkSummary> PersonWorkSummaries { get; set; }
        public DbSet<PersonWarInvalid> PersonWarInvalids { get; set; }
        public DbSet<PersonPolicyFamily> PersonPolicyFamilies { get; set; }

        // encrypted URL mappings
        public DbSet<UrlMapping> UrlMappings => Set<UrlMapping>();

        protected override void OnModelCreating(ModelBuilder mb)
        {
            mb.Entity<UserLogin>().HasKey(x => x.Username);

            mb.Entity<UserLogin>().Property(x => x.Passsword).IsRequired();

            mb.Entity<ChucVu>().ToTable("CHUCVU").HasKey(x => x.IDCHUCVU);

            mb.Entity<Doi>(e =>
            {
                e.ToTable("DOI");
                e.HasKey(x => x.IDDOI);
                e.Property(x => x.TenDoi).HasMaxLength(50).IsRequired();

                // Doi 1 - n CBCS
                e.HasMany(d => d.CBCS)
                 .WithOne(c => c.DOI)                 // property trong CBCS là DOI
                 .HasForeignKey(c => c.IDDOI)
                 .HasPrincipalKey(d => d.IDDOI)
                 .OnDelete(DeleteBehavior.Restrict);

                // Doi 1 - n HSNV
                e.HasMany(d => d.HSNV)
                 .WithOne(h => h.DOI)                 // property trong HSNV là Doi (số ít)
                 .HasForeignKey(h => h.IDDOI)
                 .HasPrincipalKey(d => d.IDDOI)
                 .OnDelete(DeleteBehavior.Restrict);

                // Doi 1 - n HSNVDetails
                e.HasMany(d => d.HSNVDetails)
                 .WithOne(dt => dt.DOI)               // property trong HSNVDetails là Doi
                 .HasForeignKey(dt => dt.IDDOI)
                 .HasPrincipalKey(d => d.IDDOI)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            mb.Entity<LoaiHS>().ToTable("LOAIHS").HasKey(x => x.IDLOAIHS);

            mb.Entity<Tinhtranghoso>().ToTable("TINHTRANGHOSO").HasKey(x => x.IDTINHTRANG);

            mb.Entity<TuHS>().ToTable("TUHOSO").HasKey(x => x.IDTUHOSO);

            mb.Entity<CBCS>(e =>
            {
                e.ToTable("CBCS");
                e.HasKey(x => x.IDCBCS);

                // CBCS n - 1 Doi
                e.HasOne(c => c.DOI)
                 .WithMany(d => d.CBCS)
                 .HasForeignKey(c => c.IDDOI)
                 .HasPrincipalKey(d => d.IDDOI)
                 .OnDelete(DeleteBehavior.Restrict);

                // CBCS n - 1 ChucVu
                e.HasOne(c => c.CHUCVU)
                 .WithMany(cv => cv.CBCSs)            // nếu ChucVu không có collection, dùng .WithMany()
                 .HasForeignKey(c => c.IDCHUCVU)
                 .HasPrincipalKey(cv => cv.IDCHUCVU)
                 .OnDelete(DeleteBehavior.Restrict);

                // CBCS 1 - n HSNV
                e.HasMany(c => c.HSNV)
                 .WithOne(h => h.CBCS)
                 .HasForeignKey(h => h.IDCBCS)
                 .HasPrincipalKey(c => c.IDCBCS)
                 .OnDelete(DeleteBehavior.Restrict);

                // CBCS 1 - n HSNVDetails
                e.HasMany(c => c.HSNVDetails)
                 .WithOne(dt => dt.CBCS)
                 .HasForeignKey(dt => dt.IDCBCS)
                 .HasPrincipalKey(c => c.IDCBCS)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            mb.Entity<HSNV>(e =>
            {
                e.ToTable("HSNV");
                e.HasKey(h => new { h.SODK, h.NAMDK, h.IDLOAIHS });

                // BẮT BUỘC: Alternate Key (Unique) để Details bám vào
                // => cùng 1 năm không được trùng SODK giữa mọi loại.
                e.HasAlternateKey(h => new { h.SODK, h.NAMDK });
                e.Property(x => x.SODK).ValueGeneratedNever();

                // HSNV -> CBCS
                e.HasOne(x => x.CBCS)
                 .WithMany(c => c.HSNV)
                 .HasForeignKey(x => x.IDCBCS)        // dùng cột IDCBCS trong HSNV
                 .HasPrincipalKey(c => c.IDCBCS)       // key của CBCS
                 .OnDelete(DeleteBehavior.Restrict);

                // HSNV -> DOI
                e.HasOne(x => x.DOI)
                 .WithMany(d => d.HSNV)
                 .HasForeignKey(x => x.IDDOI)          // dùng cột IDDOI trong HSNV
                 .HasPrincipalKey(d => d.IDDOI)
                 .OnDelete(DeleteBehavior.Restrict);

                // Chi tiết -> LoaiHS
                e.HasOne(d => d.LoaiHS)
                 .WithMany()
                 .HasForeignKey(d => d.IDLOAIHS)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            mb.Entity<HSNVDetails>(e =>
            {
                e.ToTable("HSNVDetails");
                e.HasKey(d => new { d.SODK, d.NAMDK, d.TAP }); // composite key

                e.HasOne(d => d.HSNV)
                 .WithMany(h => h.Details)
                 .HasForeignKey(d => d.SODK) // vẫn FK theo SODK
                 .HasConstraintName("FK_HSNVDETAILS_HSNV")
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(d => d.HSNV)
                 .WithMany(h => h.Details)
                 .HasForeignKey(d => new { d.SODK, d.NAMDK })
                 .HasPrincipalKey(h => new { h.SODK, h.NAMDK })
                 .OnDelete(DeleteBehavior.Cascade);

                // Chi tiết -> DOI
                e.HasOne(d => d.DOI)
                 .WithMany(c => c.HSNVDetails)
                 .HasForeignKey(d => d.IDDOI)
                 .OnDelete(DeleteBehavior.Restrict);

                // Chi tiết -> Tinhtranghoso
                e.HasOne(d => d.TinhtrangHS)
                 .WithMany()
                 .HasForeignKey(d => d.IDTINHTRANG)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            mb.Entity<PersonCore>().ToTable("PersonCore");

            mb.Entity<PersonUnitHistory>().ToTable("PersonUnitHistory");
            mb.Entity<PersonRankHistory>().ToTable("PersonRankHistory");
            mb.Entity<PersonTraining>().ToTable("PersonTraining");

            mb.Entity<RefCategory>().ToTable("RefCategory");
            mb.Entity<RefItem>().ToTable("RefItem");
            mb.Entity<Document>().ToTable("Document");

            mb.Entity<Donvi>().ToTable("DONVI");

            mb.Entity<PersonUnitHistory>(e =>
            {
                e.HasKey(x => x.UnitHisId);

                e.Property(x => x.IDCBCS).HasColumnName("IDCBCS");
                e.Property(x => x.IDDOI).HasColumnName("IDDOI");
                e.Property(x => x.IDCHUCVU).HasColumnName("IDCHUCVU");
                e.Property(x => x.IDDONVI).HasColumnName("IDDONVI");

                e.HasOne<CBCS>().WithMany().HasForeignKey(x => x.IDCBCS)
                    .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_PUH_CBCS");

                e.HasOne<Doi>().WithMany().HasForeignKey(x => x.IDDOI)
                    .OnDelete(DeleteBehavior.SetNull).HasConstraintName("FK_PUH_DOI");

                e.HasOne<ChucVu>().WithMany().HasForeignKey(x => x.IDCHUCVU)
                    .OnDelete(DeleteBehavior.SetNull).HasConstraintName("FK_PUH_CHUCVU");

                e.HasOne<Donvi>().WithMany().HasForeignKey(x => x.IDDONVI)
                    .OnDelete(DeleteBehavior.SetNull).HasConstraintName("FK_PUH_DONVI");

            });

            mb.Entity<PersonReward>().ToTable("PersonReward").HasKey(x => x.RewardId);
            mb.Entity<PersonDiscipline>().ToTable("PersonDiscipline").HasKey(x => x.DisciplineId);
            mb.Entity<PersonFamily>().ToTable("PersonFamily").HasKey(x => x.FamilyId);

            mb.Entity<PersonPolicyFamily>(e =>
            {
                e.ToTable("PersonPolicyFamily");
                e.HasKey(x => x.PolicyFamId);
                e.Property(x => x.PolicyFamId).ValueGeneratedOnAdd();
                e.HasIndex(x => new { x.IDCBCS, x.RefItemId }).IsUnique();
            });

            mb.Entity<PersonWarInvalid>(e =>
            {
                e.ToTable("PersonWarInvalid");
                e.HasKey(x => x.WarInvalidId);
                e.Property(x => x.WarInvalidId).ValueGeneratedOnAdd();
                e.HasIndex(x => new { x.IDCBCS, x.RefItemId }).IsUnique();
            });

            mb.Entity<PersonWorkSummary>(e =>
            {
                e.ToTable("PersonWorkSummary");
                e.HasKey(x => x.WorkSumId);
                e.Property(x => x.WorkSumId).ValueGeneratedOnAdd();
                e.HasIndex(x => x.IDCBCS);
                
                e.HasOne(e => e.CBCS)
                          .WithMany() // nếu CBCS có nav collection; nếu không thì .WithMany()
                          .HasForeignKey(e => e.IDCBCS)
                          .HasConstraintName("FK_PersonWorkSummary_CBCS");

            });

            // map URLs
            mb.Entity<UrlMapping>().HasIndex(x => x.Code).IsUnique();
            mb.Entity<UrlMapping>().Property(x => x.Code).HasMaxLength(32);
            mb.Entity<UrlMapping>().Property(x => x.RealPath).HasMaxLength(2048);

            base.OnModelCreating(mb);
        }
    }
}

