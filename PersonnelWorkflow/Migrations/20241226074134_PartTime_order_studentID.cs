using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonnelWorkflow.Migrations
{
    /// <inheritdoc />
    public partial class PartTime_order_studentID : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "studentID",
                table: "PartTime_order",
                type: "nvarchar(15)",
                maxLength: 15,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "studentID",
                table: "PartTime_order");
        }
    }
}
