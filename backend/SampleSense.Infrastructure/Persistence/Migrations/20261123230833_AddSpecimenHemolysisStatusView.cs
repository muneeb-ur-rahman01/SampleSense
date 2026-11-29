using Microsoft.EntityFrameworkCore.Migrations;
using SampleSense.Infrastructure.Persistence.ReadModels;

#nullable disable

namespace SampleSense.Infrastructure.Persistence.Migrations
{
    /// <summary>Adds vw_SpecimenHemolysisStatus: specimen-level rule-derived status flags for reporting.</summary>
    public partial class AddSpecimenHemolysisStatusView : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(SpecimenHemolysisStatusView.CreateSql);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($"DROP VIEW IF EXISTS dbo.{SpecimenHemolysisStatusView.ViewName};");
        }
    }
}
