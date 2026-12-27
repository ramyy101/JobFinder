using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Api.Migrations;
[DbContext(typeof(Store))]
[Migration("20261226230000_JobDetails")]
public class JobDetails : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.AddColumn<string>("Company", "Jobs", type:"nvarchar(max)", nullable:true);
        m.AddColumn<string>("Location", "Jobs", type:"nvarchar(max)", nullable:true);
        m.AddColumn<string>("Mode", "Jobs", type:"nvarchar(max)", nullable:true);
        m.AddColumn<string>("Level", "Jobs", type:"nvarchar(max)", nullable:true);
        m.AddColumn<string>("Employment", "Jobs", type:"nvarchar(max)", nullable:true);
        m.AddColumn<string>("Salary", "Jobs", type:"nvarchar(max)", nullable:true);
        m.AddColumn<string>("Skills", "Jobs", type:"nvarchar(max)", nullable:true);
        m.AddColumn<string>("Requirements", "Jobs", type:"nvarchar(max)", nullable:true);
        m.AddColumn<string>("Note", "Applications", type:"nvarchar(max)", nullable:true);
        m.AddColumn<string>("Portfolio", "Applications", type:"nvarchar(max)", nullable:true);
    }
    protected override void Down(MigrationBuilder m)
    {
        m.DropColumn("Company", "Jobs");
        m.DropColumn("Location", "Jobs");
        m.DropColumn("Mode", "Jobs");
        m.DropColumn("Level", "Jobs");
        m.DropColumn("Employment", "Jobs");
        m.DropColumn("Salary", "Jobs");
        m.DropColumn("Skills", "Jobs");
        m.DropColumn("Requirements", "Jobs");
        m.DropColumn("Note", "Applications");
        m.DropColumn("Portfolio", "Applications");
    }
}
