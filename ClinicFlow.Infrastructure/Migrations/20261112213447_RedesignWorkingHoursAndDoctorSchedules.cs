using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RedesignWorkingHoursAndDoctorSchedules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<bool>(
                name: "IsAvailable",
                table: "DoctorSchedules",
                type: "bit",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "bit",
                oldDefaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "Is24Hours",
                table: "DoctorSchedules",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "AppointmentDurationInMinutes",
                table: "Clinics",
                type: "int",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.CreateTable(
                name: "ClinicWorkingDays",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClinicId = table.Column<int>(type: "int", nullable: false),
                    Day = table.Column<int>(type: "int", nullable: false),
                    ScheduleType = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicWorkingDays", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClinicWorkingDays_Clinics_ClinicId",
                        column: x => x.ClinicId,
                        principalTable: "Clinics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DoctorSchedulePeriods",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DoctorScheduleId = table.Column<int>(type: "int", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndDayOffset = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DoctorSchedulePeriods", x => x.Id);
                    table.CheckConstraint("CK_DoctorSchedulePeriods_EndDayOffset", "[EndDayOffset] IN (0, 1)");
                    table.ForeignKey(
                        name: "FK_DoctorSchedulePeriods_DoctorSchedules_DoctorScheduleId",
                        column: x => x.DoctorScheduleId,
                        principalTable: "DoctorSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ClinicWorkingPeriods",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClinicWorkingDayId = table.Column<int>(type: "int", nullable: false),
                    OpenTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    CloseTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndDayOffset = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicWorkingPeriods", x => x.Id);
                    table.CheckConstraint("CK_ClinicWorkingPeriods_EndDayOffset", "[EndDayOffset] IN (0, 1)");
                    table.ForeignKey(
                        name: "FK_ClinicWorkingPeriods_ClinicWorkingDays_ClinicWorkingDayId",
                        column: x => x.ClinicWorkingDayId,
                        principalTable: "ClinicWorkingDays",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicWorkingDays_ClinicId",
                table: "ClinicWorkingDays",
                column: "ClinicId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicWorkingDays_ClinicId_Day",
                table: "ClinicWorkingDays",
                columns: new[] { "ClinicId", "Day" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicWorkingPeriods_ClinicWorkingDayId",
                table: "ClinicWorkingPeriods",
                column: "ClinicWorkingDayId");

            migrationBuilder.CreateIndex(
                name: "IX_DoctorSchedulePeriods_DoctorScheduleId",
                table: "DoctorSchedulePeriods",
                column: "DoctorScheduleId");

            // Backfill clinic appointment duration from existing ClinicWorkingHours
            migrationBuilder.Sql(@"
                UPDATE c
                SET c.AppointmentDurationInMinutes = src.Duration
                FROM Clinics c
                CROSS APPLY (
                    SELECT TOP 1 w.AppointmentDurationInMinutes AS Duration
                    FROM ClinicWorkingHours w
                    WHERE w.ClinicId = c.Id AND w.AppointmentDurationInMinutes > 0
                    ORDER BY w.IsClosed ASC, w.Id ASC
                ) src;
            ");

            // Backfill ClinicWorkingDays (one row per ClinicId + Day)
            migrationBuilder.Sql(@"
                INSERT INTO ClinicWorkingDays (ClinicId, [Day], ScheduleType)
                SELECT
                    w.ClinicId,
                    w.[Day],
                    CASE
                        WHEN MIN(CAST(w.IsClosed AS INT)) = 1 THEN 0
                        WHEN MAX(CASE WHEN w.IsClosed = 0 AND w.OpenTime = w.CloseTime THEN 1 ELSE 0 END) = 1 THEN 1
                        ELSE 2
                    END
                FROM ClinicWorkingHours w
                GROUP BY w.ClinicId, w.[Day];
            ");

            // Backfill ClinicWorkingPeriods for Custom working days
            migrationBuilder.Sql(@"
                INSERT INTO ClinicWorkingPeriods (ClinicWorkingDayId, OpenTime, CloseTime, EndDayOffset)
                SELECT
                    cwd.Id,
                    w.OpenTime,
                    w.CloseTime,
                    CASE WHEN w.CloseTime < w.OpenTime THEN CAST(1 AS tinyint) ELSE CAST(0 AS tinyint) END
                FROM ClinicWorkingHours w
                INNER JOIN ClinicWorkingDays cwd ON cwd.ClinicId = w.ClinicId AND cwd.[Day] = w.[Day]
                WHERE cwd.ScheduleType = 2 AND w.IsClosed = 0 AND w.OpenTime <> w.CloseTime;
            ");

            // Deduplicate DoctorSchedules by (DoctorId, DayOfWeek) before creating unique index
            migrationBuilder.Sql(@"
                ;WITH DuplicateSchedules AS (
                    SELECT Id, ROW_NUMBER() OVER (PARTITION BY DoctorId, DayOfWeek ORDER BY Id) AS rn
                    FROM DoctorSchedules
                )
                DELETE FROM DuplicateSchedules WHERE rn > 1;
            ");

            // Backfill DoctorSchedules.Is24Hours and DoctorSchedulePeriods
            migrationBuilder.Sql(@"
                UPDATE DoctorSchedules
                SET Is24Hours = 1
                WHERE IsAvailable = 1 AND StartTime IS NOT NULL AND EndTime IS NOT NULL AND StartTime = EndTime;

                INSERT INTO DoctorSchedulePeriods (DoctorScheduleId, StartTime, EndTime, EndDayOffset)
                SELECT
                    ds.Id,
                    ds.StartTime,
                    ds.EndTime,
                    CASE WHEN ds.EndTime < ds.StartTime THEN CAST(1 AS tinyint) ELSE CAST(0 AS tinyint) END
                FROM DoctorSchedules ds
                WHERE ds.IsAvailable = 1 AND ds.StartTime IS NOT NULL AND ds.EndTime IS NOT NULL AND ds.StartTime <> ds.EndTime;
            ");

            migrationBuilder.DropTable(
                name: "ClinicWorkingHours");

            migrationBuilder.DropIndex(
                name: "IX_DoctorSchedules_DoctorId_DayOfWeek",
                table: "DoctorSchedules");

            migrationBuilder.DropIndex(
                name: "IX_DoctorSchedules_DoctorId_DayOfWeek_StartTime_EndTime",
                table: "DoctorSchedules");

            migrationBuilder.DropColumn(
                name: "EndTime",
                table: "DoctorSchedules");

            migrationBuilder.DropColumn(
                name: "StartTime",
                table: "DoctorSchedules");

            migrationBuilder.CreateIndex(
                name: "IX_DoctorSchedules_DoctorId_DayOfWeek",
                table: "DoctorSchedules",
                columns: new[] { "DoctorId", "DayOfWeek" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClinicWorkingPeriods");

            migrationBuilder.DropTable(
                name: "DoctorSchedulePeriods");

            migrationBuilder.DropTable(
                name: "ClinicWorkingDays");

            migrationBuilder.DropIndex(
                name: "IX_DoctorSchedules_DoctorId_DayOfWeek",
                table: "DoctorSchedules");

            migrationBuilder.DropColumn(
                name: "Is24Hours",
                table: "DoctorSchedules");

            migrationBuilder.DropColumn(
                name: "AppointmentDurationInMinutes",
                table: "Clinics");

            migrationBuilder.AlterColumn<bool>(
                name: "IsAvailable",
                table: "DoctorSchedules",
                type: "bit",
                nullable: false,
                defaultValue: true,
                oldClrType: typeof(bool),
                oldType: "bit",
                oldDefaultValue: false);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "EndTime",
                table: "DoctorSchedules",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "StartTime",
                table: "DoctorSchedules",
                type: "time",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ClinicWorkingHours",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClinicId = table.Column<int>(type: "int", nullable: false),
                    AppointmentDurationInMinutes = table.Column<int>(type: "int", nullable: false),
                    CloseTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    Day = table.Column<int>(type: "int", nullable: false),
                    IsClosed = table.Column<bool>(type: "bit", nullable: false),
                    OpenTime = table.Column<TimeOnly>(type: "time", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicWorkingHours", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClinicWorkingHours_Clinics_ClinicId",
                        column: x => x.ClinicId,
                        principalTable: "Clinics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorSchedules_DoctorId_DayOfWeek",
                table: "DoctorSchedules",
                columns: new[] { "DoctorId", "DayOfWeek" });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorSchedules_DoctorId_DayOfWeek_StartTime_EndTime",
                table: "DoctorSchedules",
                columns: new[] { "DoctorId", "DayOfWeek", "StartTime", "EndTime" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicWorkingHours_ClinicId",
                table: "ClinicWorkingHours",
                column: "ClinicId");
        }
    }
}
