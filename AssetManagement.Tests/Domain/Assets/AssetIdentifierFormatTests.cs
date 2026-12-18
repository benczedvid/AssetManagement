using AssetManagement.Domain.Entities.Assets;
using AssetManagement.Domain.Entities.Assets.Exceptions;
using AssetManagement.Tests.Builders;

namespace AssetManagement.Tests.Domain.Assets
{
    [TestClass]
    public sealed class AssetIdentifierFormatTests
    {
        [TestMethod]
        [DataRow("74:5D:22:3A:76:C7", "74:5D:22:3A:76:C7")]
        [DataRow("74:5d:22:3a:76:c7", "74:5D:22:3A:76:C7")]
        [DataRow("74-5D-22-3A-76-C7", "74:5D:22:3A:76:C7")]
        [DataRow("  74:5D:22:3A:76:C7  ", "74:5D:22:3A:76:C7")]
        public void NormalizeMacAddress_Should_Return_Canonical_Form(string input, string expected)
        {
            var result = AssetIdentifierFormat.NormalizeMacAddress(input, "macAddress", "MAC-cím");

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        [DataRow("74:5D:22:3A:76")]
        [DataRow("74:5D:22:3A:76:C7:00")]
        [DataRow("745D223A76C7")]
        [DataRow("74:5D:22:3A:76:G7")]
        [DataRow("74.5D.22.3A.76.C7")]
        [DataRow("N/A")]
        public void NormalizeMacAddress_Should_Reject_Invalid_Format(string input)
        {
            var exception = Assert.ThrowsExactly<InvalidAssetIdentifierFormatException>(
                () => AssetIdentifierFormat.NormalizeMacAddress(input, "macAddress", "MAC-cím"));

            Assert.AreEqual("macAddress", exception.ParamName);
            Assert.AreEqual("A(z) MAC-cím formátuma nem megfelelő. Példa: AA:BB:CC:DD:EE:FF", exception.UserMessage);
        }

        [TestMethod]
        public void NormalizeMacAddress_Should_Return_Null_For_Null()
        {
            Assert.IsNull(AssetIdentifierFormat.NormalizeMacAddress(null, "macAddress", "MAC-cím"));
        }

        [TestMethod]
        [DataRow("356938035643809")]
        [DataRow(" 356938035643809 ")]
        public void NormalizeImei_Should_Accept_Fifteen_Digits(string input)
        {
            Assert.AreEqual("356938035643809", AssetIdentifierFormat.NormalizeImei(input, "imei"));
        }

        [TestMethod]
        [DataRow("35693803564380")]
        [DataRow("3569380356438090")]
        [DataRow("35693803564380A")]
        [DataRow("356 938 035 643 809")]
        public void NormalizeImei_Should_Reject_Invalid_Format(string input)
        {
            var exception = Assert.ThrowsExactly<InvalidAssetIdentifierFormatException>(
                () => AssetIdentifierFormat.NormalizeImei(input, "imei"));

            Assert.AreEqual("imei", exception.ParamName);
        }

        [TestMethod]
        public void UpdateDetails_Should_Reject_Invalid_Mac_Address_Without_Changing_The_Asset()
        {
            var asset = new AssetBuilder().WithAssetName("Original").Build();
            var originalMacAddress = asset.MacAddress;

            Assert.ThrowsExactly<InvalidAssetIdentifierFormatException>(() => asset.UpdateDetails(
                assetName: "Changed",
                assetType: asset.AssetType,
                assetStatus: asset.AssetStatus,
                manufacturer: asset.Manufacturer,
                model: asset.Model,
                assignedStoreId: asset.AssignedStoreId,
                rfidTagId: null,
                assignedUserId: null,
                macAddress: "not-a-mac",
                wifiMacAddress: null,
                imei: null,
                operatingSystem: null,
                operatingSystemVersion: null,
                warrantyEndDate: null));

            Assert.AreEqual("Original", asset.AssetName);
            Assert.AreEqual(originalMacAddress, asset.MacAddress);
        }

        [TestMethod]
        public void UpdateDetails_Should_Normalize_Mac_Addresses()
        {
            var asset = new AssetBuilder().Build();

            asset.UpdateDetails(
                assetName: asset.AssetName,
                assetType: asset.AssetType,
                assetStatus: asset.AssetStatus,
                manufacturer: asset.Manufacturer,
                model: asset.Model,
                assignedStoreId: asset.AssignedStoreId,
                rfidTagId: null,
                assignedUserId: null,
                macAddress: "a1-b2-c3-d4-e5-f6",
                wifiMacAddress: "0a:1b:2c:3d:4e:5f",
                imei: "356938035643809",
                operatingSystem: null,
                operatingSystemVersion: null,
                warrantyEndDate: null);

            Assert.AreEqual("A1:B2:C3:D4:E5:F6", asset.MacAddress);
            Assert.AreEqual("0A:1B:2C:3D:4E:5F", asset.WiFiMacAddress);
            Assert.AreEqual("356938035643809", asset.Imei);
        }

        [TestMethod]
        public void Create_Should_Reject_Invalid_Wifi_Mac_Address()
        {
            var exception = Assert.ThrowsExactly<InvalidAssetIdentifierFormatException>(
                () => new AssetBuilder().WithWiFiMacAddress("00:00:00:00:00").Build());

            Assert.AreEqual("wifiMacAddress", exception.ParamName);
        }

        [TestMethod]
        public void Create_Should_Reject_Invalid_Imei()
        {
            Assert.ThrowsExactly<InvalidAssetIdentifierFormatException>(
                () => new AssetBuilder().WithImei("12345").Build());
        }
    }
}
