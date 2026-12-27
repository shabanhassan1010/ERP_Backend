namespace ErpSystem.Domain.Enums;

// The position of a job title. A smaller number is a higher position.
// ": byte" makes the column tinyint. The numbers are stored in the database: never change them.
public enum PositionLevel : byte
{
    Owner = 1,
    Manager = 2,
    Supervisor = 3,
    Employee = 4
}
