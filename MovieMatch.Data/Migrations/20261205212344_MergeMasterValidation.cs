using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MovieMatch.Data.Migrations
{
    /// <inheritdoc />
    public partial class MergeMasterValidation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<bool>(
                name: "MustChangePassword",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "bit");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Reviews_Text",
                table: "Reviews",
                sql: "LEN(LTRIM(RTRIM([Text]))) BETWEEN 1 AND 2000");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Movies_Title",
                table: "Movies",
                sql: "LEN(LTRIM(RTRIM([Title]))) BETWEEN 1 AND 200");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Languages_Name",
                table: "Languages",
                sql: "LEN(LTRIM(RTRIM([Name]))) BETWEEN 1 AND 50");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Genres_Name",
                table: "Genres",
                sql: "LEN(LTRIM(RTRIM([Name]))) BETWEEN 1 AND 50");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Reviews_Text",
                table: "Reviews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Movies_Title",
                table: "Movies");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Languages_Name",
                table: "Languages");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Genres_Name",
                table: "Genres");

            migrationBuilder.AlterColumn<bool>(
                name: "MustChangePassword",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "bit",
                oldDefaultValue: false);
        }
    }
}
