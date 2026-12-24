using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoWhatta.API.Product.Migrations
{
    /// <inheritdoc />
    public partial class AddFieldPartnerApprovalStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApprovalStatus",
                table: "FieldPartner",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Approved");   // every partner that exists today is approved; new sign-ups are inserted as Pending
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApprovalStatus",
                table: "FieldPartner");
        }
    }
}
