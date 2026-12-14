// <copyright file="ItemTotalLevelRequirementTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests item level requirements against the level, with or without the master level.
/// </summary>
[TestFixture]
public class ItemTotalLevelRequirementTest
{
    /// <summary>
    /// Tests the requirement attribute and the equipment check at the level boundary, with the master level counted
    /// (<see cref="GameConfiguration.ItemLevelRequirementCountsMasterLevel"/>) and without.
    /// </summary>
    /// <param name="level">The normal level.</param>
    /// <param name="masterLevel">The master level.</param>
    /// <param name="requiredLevel">The required level.</param>
    /// <param name="countsMasterLevel">The value of <see cref="GameConfiguration.ItemLevelRequirementCountsMasterLevel"/>.</param>
    /// <param name="expected">Whether the character meets the requirement.</param>
    [TestCase(400, 50, 450, true, true)]
    [TestCase(400, 49, 450, true, false)]
    [TestCase(400, 0, 400, true, true)]
    [TestCase(399, 0, 400, true, false)]
    [TestCase(400, 1200, 1600, true, true)]
    [TestCase(400, 1199, 1600, true, false)]
    [TestCase(400, 50, 450, false, false)]
    [TestCase(400, 49, 449, true, true)]
    [TestCase(400, 49, 449, false, false)]
    [TestCase(400, 0, 400, false, true)]
    [TestCase(10, 300, 300, true, true)]
    [TestCase(10, 300, 300, false, false)]
    public async ValueTask ItemLevelRequirementAsync(int level, int masterLevel, int requiredLevel, bool countsMasterLevel, bool expected)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var attributes = player.Attributes!;
        attributes.AddAttributeRelationship(new AttributeRelationship(Stats.TotalLevel, 1, Stats.Level), attributes, AggregateType.AddRaw);
        attributes.AddAttributeRelationship(new AttributeRelationship(Stats.TotalLevel, 1, Stats.MasterLevel), attributes, AggregateType.AddRaw);
        attributes[Stats.Level] = level;
        attributes[Stats.MasterLevel] = masterLevel;
        var definitionMock = new Mock<ItemDefinition>();
        definitionMock.SetupAllProperties();
        definitionMock.Setup(d => d.QualifiedCharacters).Returns(new List<CharacterClass> { player.SelectedCharacter!.CharacterClass! });
        definitionMock.Setup(d => d.Requirements).Returns(new List<AttributeRequirement>());
        var definition = definitionMock.Object;
        definition.Requirements.Add(new BasicModel.AttributeRequirement { Attribute = Stats.Level, MinimumValue = requiredLevel });
        var item = new BasicModel.Item { Definition = definition };
        var configuration = player.GameContext.Configuration;
        Mock.Get(configuration).Setup(c => c.ItemStatProfiles).Returns(TestItemStatProfiles.Configuration.ItemStatProfiles);
        configuration.ItemLevelRequirementCountsMasterLevel = countsMasterLevel;

        Assert.Multiple(() =>
        {
            Assert.That(attributes[Stats.TotalLevel], Is.EqualTo(level + masterLevel));
            Assert.That(item.GetRequirements(configuration).Single(), Is.EqualTo((countsMasterLevel ? Stats.TotalLevel : Stats.Level, requiredLevel)));
            Assert.That(player.CompliesRequirements(item), Is.EqualTo(expected));
        });
    }

    /// <summary>
    /// Tests that a new game configuration counts the master level.
    /// </summary>
    [Test]
    public void MasterLevelCountsByDefault()
    {
        Assert.That(new BasicModel.GameConfiguration().ItemLevelRequirementCountsMasterLevel, Is.True);
    }
}
