using System;
using System.Collections.Generic;
using FluentAssertions;
using MTM_Receiving_Application.Module_Dunnage.Helpers;
using MTM_Receiving_Application.Module_Dunnage.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Dunnage.Helpers;

public sealed class Helper_DunnageLabelContentTests
{
    [Fact]
    public void Build_ShouldCarryTheLoadsOwnValues_WhenTheLoadIsFullyFilled()
    {
        var load = Load();

        var content = Helper_DunnageLabelContent.Build(load, 1, 1);

        content.PartId.Should().Be("TEST-PART");
        content.DunnageTypeName.Should().Be("Test Type");
        content.Quantity.Should().Be(5);
        content.QuantityTypeName.Should().Be("Skid");
        content.PoNumber.Should().Be("TEST-PO");
        content.Location.Should().Be("TEST-LOCATION");
        content.EmployeeNumber.Should().Be(4321);
        content.PartInventoryStatus.Should().Be("Not Inventoried");
    }

    [Fact]
    public void Build_ShouldFallBackToTheTypeCode_WhenTheTypeCarriesNoName()
    {
        var load = Load();
        load.TypeName = string.Empty;
        load.DunnageType = "TEST-CODE";

        var content = Helper_DunnageLabelContent.Build(load, 1, 1);

        // A type with no name still prints something an operator can recognise.
        content.DunnageTypeName.Should().Be("TEST-CODE");
    }

    [Fact]
    public void Build_ShouldNameThePopulatedSlots_WhenTheTypeDeclaresNoFields()
    {
        var load = Load();
        load.UdcFields = null;
        load.Udc3 = "TEST-VALUE";

        var content = Helper_DunnageLabelContent.Build(load, 1, 1);

        content.Udcs.Should().ContainSingle();
        content.Udcs[0].Slot.Should().Be(3);
        content.Udcs[0].Name.Should().Be("UDC3");
        content.Udcs[0].Value.Should().Be("TEST-VALUE");
    }

    [Fact]
    public void Build_ShouldOmitBlankSlots_WhenTheTypeDeclaresNoFields()
    {
        var load = Load();
        load.UdcFields = null;

        var content = Helper_DunnageLabelContent.Build(load, 1, 1);

        content.Udcs.Should().BeEmpty(
            "a type with no custom fields must not print empty UDC1..UDC10 lines"
        );
    }

    [Fact]
    public void Build_ShouldUseTheDeclaredNames_WhenTheTypeDeclaresFields()
    {
        var load = Load();
        load.UdcFields =
        (Model_CustomFieldDefinition[])[
            new Model_CustomFieldDefinition { DisplayOrder = 2, FieldName = "TEST-FIELD" },
        ];
        load.Udc2 = "TEST-VALUE";

        var content = Helper_DunnageLabelContent.Build(load, 1, 1);

        content.Udcs.Should().ContainSingle();
        content.Udcs[0].Slot.Should().Be(2);
        content.Udcs[0].Name.Should().Be("TEST-FIELD");
        content.Udcs[0].Value.Should().Be("TEST-VALUE");
    }

    [Fact]
    public void BuildAll_ShouldNumberTheTags_WhenSeveralLoadsArePrintedTogether()
    {
        var contents = Helper_DunnageLabelContent.BuildAll((Model_DunnageLoad[])[Load(), Load(), Load()]);

        contents.Should().HaveCount(3);
        contents[0].LabelSequence.Should().Be(1);
        contents[1].LabelSequence.Should().Be(2);
        contents[2].LabelSequence.Should().Be(3);
        contents.Should().OnlyContain(content => content.LabelTotal == 3);
    }

    [Fact]
    public void BuildAll_ShouldThrow_WhenTheLoadsAreMissing()
    {
        var act = () => Helper_DunnageLabelContent.BuildAll(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    private static Model_DunnageLoad Load() =>
        new()
        {
            LoadUuid = Guid.NewGuid(),
            PartId = "TEST-PART",
            TypeName = "Test Type",
            Quantity = 5,
            QuantityType = "Skid",
            PoNumber = "TEST-PO",
            Location = "TEST-LOCATION",
            InventoryMethod = "Not Inventoried",
            ReceivedDate = DateTime.Today,
            EmployeeNumber = 4321,
        };
}
