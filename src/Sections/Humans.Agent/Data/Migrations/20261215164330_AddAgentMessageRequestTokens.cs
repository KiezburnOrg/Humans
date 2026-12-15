using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Humans.Agent.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAgentMessageRequestTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RequestTokens",
                table: "agent_messages",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RequestTokens",
                table: "agent_messages");
        }
    }
}
