using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace QuestHub.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Enemies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    MaxHealth = table.Column<int>(type: "int", nullable: false),
                    AttackDamage = table.Column<int>(type: "int", nullable: false),
                    CoinReward = table.Column<int>(type: "int", nullable: false),
                    XpReward = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Enemies", x => x.Id);
                    table.CheckConstraint("CK_Enemies_Values", "MaxHealth > 0 AND AttackDamage >= 0");
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    Category = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    BasePrice = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Healing = table.Column<int>(type: "int", nullable: false),
                    AttackBonus = table.Column<int>(type: "int", nullable: false),
                    Defence = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Items", x => x.Id);
                    table.CheckConstraint("CK_Items_Price", "BasePrice >= 0");
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Quests",
                columns: table => new
                {
                    Id = table.Column<string>(type: "varchar(5)", maxLength: 5, nullable: false),
                    Title = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: false),
                    RewardCoins = table.Column<int>(type: "int", nullable: false),
                    RewardXp = table.Column<int>(type: "int", nullable: false),
                    DaysAllowed = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Quests", x => x.Id);
                    table.CheckConstraint("CK_Quests_Reward", "RewardCoins >= 0 AND RewardXp >= 0");
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Players",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    CharacterType = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    Health = table.Column<int>(type: "int", nullable: false),
                    MaxHealth = table.Column<int>(type: "int", nullable: false),
                    Coins = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Xp = table.Column<int>(type: "int", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    GameStartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DaysPassed = table.Column<int>(type: "int", nullable: false),
                    Turns = table.Column<int>(type: "int", nullable: false),
                    NextItemSlot = table.Column<int>(type: "int", nullable: false),
                    RuinsRewardDay = table.Column<DateOnly>(type: "date", nullable: true),
                    RuinsRewardsToday = table.Column<int>(type: "int", nullable: false),
                    ClueFound = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    TigerDefeatedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    GuardianDefeated = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    RiddleA = table.Column<int>(type: "int", nullable: true),
                    RiddleB = table.Column<int>(type: "int", nullable: true),
                    MapAnnounced = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    GateOpen = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    EquippedWeaponId = table.Column<int>(type: "int", nullable: true),
                    EquippedArmorId = table.Column<int>(type: "int", nullable: true),
                    Version = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Players", x => x.Id);
                    table.CheckConstraint("CK_Players_Coins", "Coins >= 0");
                    table.CheckConstraint("CK_Players_Health", "Health >= 0 AND Health <= MaxHealth AND MaxHealth > 0");
                    table.CheckConstraint("CK_Players_Progress", "Xp >= 0 AND Level >= 1");
                    table.ForeignKey(
                        name: "FK_Players_Items_EquippedArmorId",
                        column: x => x.EquippedArmorId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Players_Items_EquippedWeaponId",
                        column: x => x.EquippedWeaponId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "QuestPrerequisites",
                columns: table => new
                {
                    QuestId = table.Column<string>(type: "varchar(5)", nullable: false),
                    RequiredQuestId = table.Column<string>(type: "varchar(5)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestPrerequisites", x => new { x.QuestId, x.RequiredQuestId });
                    table.ForeignKey(
                        name: "FK_QuestPrerequisites_Quests_QuestId",
                        column: x => x.QuestId,
                        principalTable: "Quests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_QuestPrerequisites_Quests_RequiredQuestId",
                        column: x => x.RequiredQuestId,
                        principalTable: "Quests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "AdventureEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    PlayerId = table.Column<int>(type: "int", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    EventType = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    Location = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    EnemyName = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true),
                    QuestId = table.Column<string>(type: "varchar(5)", maxLength: 5, nullable: true),
                    CoinsChange = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    DamageReceived = table.Column<int>(type: "int", nullable: false),
                    BattleResult = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    Description = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdventureEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdventureEvents_Players_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "Players",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AdventureEvents_Quests_QuestId",
                        column: x => x.QuestId,
                        principalTable: "Quests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "PlayerInventory",
                columns: table => new
                {
                    PlayerId = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    SlotNumber = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerInventory", x => new { x.PlayerId, x.ItemId });
                    table.CheckConstraint("CK_PlayerInventory_Quantity", "Quantity > 0");
                    table.ForeignKey(
                        name: "FK_PlayerInventory_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PlayerInventory_Players_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "Players",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "PlayerLocations",
                columns: table => new
                {
                    PlayerId = table.Column<int>(type: "int", nullable: false),
                    Location = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerLocations", x => new { x.PlayerId, x.Location });
                    table.ForeignKey(
                        name: "FK_PlayerLocations_Players_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "Players",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "PlayerQuests",
                columns: table => new
                {
                    PlayerId = table.Column<int>(type: "int", nullable: false),
                    QuestId = table.Column<string>(type: "varchar(5)", nullable: false),
                    Status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CompletionDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Deadline = table.Column<DateOnly>(type: "date", nullable: true),
                    RewardClaimed = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerQuests", x => new { x.PlayerId, x.QuestId });
                    table.CheckConstraint("CK_PlayerQuests_Dates", "CompletionDate IS NULL OR (StartDate IS NOT NULL AND CompletionDate >= StartDate)");
                    table.ForeignKey(
                        name: "FK_PlayerQuests_Players_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "Players",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PlayerQuests_Quests_QuestId",
                        column: x => x.QuestId,
                        principalTable: "Quests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "QuestRewardClaims",
                columns: table => new
                {
                    PlayerId = table.Column<int>(type: "int", nullable: false),
                    QuestId = table.Column<string>(type: "varchar(5)", nullable: false),
                    Coins = table.Column<int>(type: "int", nullable: false),
                    Xp = table.Column<int>(type: "int", nullable: false),
                    ClaimedOn = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestRewardClaims", x => new { x.PlayerId, x.QuestId });
                    table.ForeignKey(
                        name: "FK_QuestRewardClaims_Players_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "Players",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_QuestRewardClaims_Quests_QuestId",
                        column: x => x.QuestId,
                        principalTable: "Quests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "CombatHistory",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    PlayerId = table.Column<int>(type: "int", nullable: false),
                    EnemyId = table.Column<int>(type: "int", nullable: false),
                    AdventureEventId = table.Column<long>(type: "bigint", nullable: false),
                    Outcome = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    DamageReceived = table.Column<int>(type: "int", nullable: false),
                    CoinsReward = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    XpReward = table.Column<int>(type: "int", nullable: false),
                    FoughtAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CombatHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CombatHistory_AdventureEvents_AdventureEventId",
                        column: x => x.AdventureEventId,
                        principalTable: "AdventureEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CombatHistory_Enemies_EnemyId",
                        column: x => x.EnemyId,
                        principalTable: "Enemies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CombatHistory_Players_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "Players",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.InsertData(
                table: "Enemies",
                columns: new[] { "Id", "AttackDamage", "CoinReward", "MaxHealth", "Name", "XpReward" },
                values: new object[,]
                {
                    { 1, 5, 3, 20, "Frog", 10 },
                    { 2, 10, 6, 40, "Snake", 20 },
                    { 3, 20, 12, 70, "Tiger", 35 },
                    { 4, 15, 30, 100, "Temple Guardian", 60 }
                });

            migrationBuilder.InsertData(
                table: "Items",
                columns: new[] { "Id", "AttackBonus", "BasePrice", "Category", "Defence", "Healing", "Name" },
                values: new object[,]
                {
                    { 1, 0, 2m, "Consumable", 0, 3, "Food" },
                    { 2, 0, 5m, "Consumable", 0, 10, "Healing Potion" },
                    { 3, 0, 0m, "Key", 0, 0, "Temple Key" },
                    { 4, 0, 12m, "Armor", 3, 0, "Basic Armor" },
                    { 5, 0, 25m, "Armor", 6, 0, "Advanced Armor" },
                    { 6, 15, 18m, "Weapon", 0, 0, "Warrior Sword" },
                    { 7, 10, 16m, "Weapon", 0, 0, "Ranger Bow" }
                });

            migrationBuilder.InsertData(
                table: "Quests",
                columns: new[] { "Id", "DaysAllowed", "Description", "RewardCoins", "RewardXp", "Title" },
                values: new object[,]
                {
                    { "Q1", null, "Explore the Ancient Ruins and find the Temple Clue.", 10, 20, "Find the Clue" },
                    { "Q2", null, "Find the key in the Cave or the Ruins.", 15, 30, "Obtain Temple Key" },
                    { "Q3", 3, "Defeat a Tiger in the Forest within 3 days.", 20, 40, "Defeat the Tiger" },
                    { "Q4", null, "Open the Locked Gate and defeat the Temple Guardian.", 50, 0, "Enter the Lost Temple" }
                });

            migrationBuilder.InsertData(
                table: "QuestPrerequisites",
                columns: new[] { "QuestId", "RequiredQuestId" },
                values: new object[,]
                {
                    { "Q2", "Q1" },
                    { "Q3", "Q1" },
                    { "Q4", "Q1" },
                    { "Q4", "Q2" },
                    { "Q4", "Q3" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdventureEvents_PlayerId_EventType",
                table: "AdventureEvents",
                columns: new[] { "PlayerId", "EventType" });

            migrationBuilder.CreateIndex(
                name: "IX_AdventureEvents_PlayerId_Sequence",
                table: "AdventureEvents",
                columns: new[] { "PlayerId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdventureEvents_QuestId",
                table: "AdventureEvents",
                column: "QuestId");

            migrationBuilder.CreateIndex(
                name: "IX_CombatHistory_AdventureEventId",
                table: "CombatHistory",
                column: "AdventureEventId");

            migrationBuilder.CreateIndex(
                name: "IX_CombatHistory_EnemyId",
                table: "CombatHistory",
                column: "EnemyId");

            migrationBuilder.CreateIndex(
                name: "IX_CombatHistory_PlayerId_EnemyId",
                table: "CombatHistory",
                columns: new[] { "PlayerId", "EnemyId" });

            migrationBuilder.CreateIndex(
                name: "IX_Enemies_Name",
                table: "Enemies",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Items_Name",
                table: "Items",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlayerInventory_ItemId",
                table: "PlayerInventory",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerQuests_PlayerId_Status",
                table: "PlayerQuests",
                columns: new[] { "PlayerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PlayerQuests_QuestId",
                table: "PlayerQuests",
                column: "QuestId");

            migrationBuilder.CreateIndex(
                name: "IX_Players_EquippedArmorId",
                table: "Players",
                column: "EquippedArmorId");

            migrationBuilder.CreateIndex(
                name: "IX_Players_EquippedWeaponId",
                table: "Players",
                column: "EquippedWeaponId");

            migrationBuilder.CreateIndex(
                name: "IX_Players_Name",
                table: "Players",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuestPrerequisites_RequiredQuestId",
                table: "QuestPrerequisites",
                column: "RequiredQuestId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestRewardClaims_QuestId",
                table: "QuestRewardClaims",
                column: "QuestId");

            migrationBuilder.CreateIndex(
                name: "IX_Quests_Title",
                table: "Quests",
                column: "Title",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CombatHistory");

            migrationBuilder.DropTable(
                name: "PlayerInventory");

            migrationBuilder.DropTable(
                name: "PlayerLocations");

            migrationBuilder.DropTable(
                name: "PlayerQuests");

            migrationBuilder.DropTable(
                name: "QuestPrerequisites");

            migrationBuilder.DropTable(
                name: "QuestRewardClaims");

            migrationBuilder.DropTable(
                name: "AdventureEvents");

            migrationBuilder.DropTable(
                name: "Enemies");

            migrationBuilder.DropTable(
                name: "Players");

            migrationBuilder.DropTable(
                name: "Quests");

            migrationBuilder.DropTable(
                name: "Items");
        }
    }
}
