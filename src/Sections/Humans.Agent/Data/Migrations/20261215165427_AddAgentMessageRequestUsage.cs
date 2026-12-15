using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Humans.Agent.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAgentMessageRequestUsage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RequestCachedTokens",
                table: "agent_messages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RequestInputTokens",
                table: "agent_messages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RequestOutputTokens",
                table: "agent_messages",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RequestCachedTokens",
                table: "agent_messages");

            migrationBuilder.DropColumn(
                name: "RequestInputTokens",
                table: "agent_messages");

            migrationBuilder.DropColumn(
                name: "RequestOutputTokens",
                table: "agent_messages");
        }
    }
}
