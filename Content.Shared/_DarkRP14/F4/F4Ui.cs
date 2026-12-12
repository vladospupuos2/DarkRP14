// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Serialization;

namespace Content.Shared._DarkRP14.F4;

[Serializable, NetSerializable]
public enum F4UiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed class F4SelectJobMessage : BoundUserInterfaceMessage
{
    public string JobId;

    public F4SelectJobMessage(string jobId)
    {
        JobId = jobId;
    }
}

[Serializable, NetSerializable]
public sealed class F4SpawnEntityMessage : BoundUserInterfaceMessage
{
    public string EntityId;
    public bool Weapon;

    public F4SpawnEntityMessage(string entityId, bool weapon)
    {
        EntityId = entityId;
        Weapon = weapon;
    }
}

[Serializable, NetSerializable]
public sealed class F4DepartmentData
{
    public string Id;
    public string Name;
    public string Description;
    public string Color;
    public List<F4JobData> Jobs;

    public F4DepartmentData(string id, string name, string description, string color, List<F4JobData> jobs)
    {
        Id = id;
        Name = name;
        Description = description;
        Color = color;
        Jobs = jobs;
    }
}

[Serializable, NetSerializable]
public sealed class F4JobData
{
    public string Id;
    public string Name;
    public string Description;
    public string Department;

    public F4JobData(string id, string name, string description, string department)
    {
        Id = id;
        Name = name;
        Description = description;
        Department = department;
    }
}

[Serializable, NetSerializable]
public sealed class F4ShopData
{
    public string Id;
    public string Name;
    public string Description;
    public List<string> Entities;
    public List<string> Weapons;

    public F4ShopData(string id, string name, string description, List<string> entities, List<string> weapons)
    {
        Id = id;
        Name = name;
        Description = description;
        Entities = entities;
        Weapons = weapons;
    }
}

[Serializable, NetSerializable]
public sealed class F4UiState : BoundUserInterfaceState
{
    public List<F4DepartmentData> Departments;
    public List<F4ShopData> Shops;
    public List<F4ItemData> Entities;
    public List<F4ItemData> Weapons;
    public string CurrentJob;

    public F4UiState(
        List<F4DepartmentData> departments,
        List<F4ShopData> shops,
        List<F4ItemData> entities,
        List<F4ItemData> weapons,
        string currentJob)
    {
        Departments = departments;
        Shops = shops;
        Entities = entities;
        Weapons = weapons;
        CurrentJob = currentJob;
    }
}

[Serializable, NetSerializable]
public sealed class F4ItemData
{
    public string Id;
    public string Name;
    public string Description;

    public F4ItemData(string id, string name, string description)
    {
        Id = id;
        Name = name;
        Description = description;
    }
}
