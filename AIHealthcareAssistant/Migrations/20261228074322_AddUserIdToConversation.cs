
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AIHealthcareAssistant.Migrations
{
    public partial class AddUserIdToConversation : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "Conversations",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UserId",
                table: "Conversations");
        }
    }
}
