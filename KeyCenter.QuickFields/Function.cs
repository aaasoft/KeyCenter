using KeyCenter.Core.Utils;
using Quick.Fields;

namespace KeyCenter.QuickFields;

public class Function
{
    private const string TXT_LICENSE = nameof(TXT_LICENSE);
    private const string BTN_CHECK_LICENSE = nameof(BTN_CHECK_LICENSE);
    private const string BTN_UPDATE_LICENSE = nameof(BTN_UPDATE_LICENSE);

    public static FieldForGet GetLicenseConfigGroup(FieldsForPostContainer request, bool isReadOnly, string groupKey, string groupName, string productName, string publicKey, string licenseCode, Action<string> setLicense, Action<string> updateLicense)
    {
        var list = new List<FieldForGet>();
        if (request != null)
        {
            licenseCode = request.GetFieldValue(groupKey, TXT_LICENSE);
            setLicense(licenseCode);
            if (request.IsFieldIdsMatch(groupKey, BTN_CHECK_LICENSE))
            {
                if (string.IsNullOrEmpty(licenseCode))
                {
                    list.Add(
                        new()
                        {
                            Type = FieldType.MessageBox,
                            Name = "验证",
                            Description = $"授权码无效!",
                        }
                    );
                }
                else
                {
                    //如果是查看硬件信息
                    if (licenseCode == "hwinfo")
                    {
                        list.Add(
                            new()
                            {
                                Type = FieldType.MessageBox,
                                Name = "硬件信息",
                                Description = LicenseUtils.GetHardwareInfo(),
                            }
                        );
                    }
                    else
                    {
                        DateTime licenseExpireTime = default;
                        var checkRet = LicenseUtils.VerifyKey(productName, licenseCode, publicKey, ref licenseExpireTime);
                        if (checkRet)
                            list.Add(
                                new()
                                {
                                    Type = FieldType.MessageBox,
                                    Name = "验证",
                                    Description = $"授权码有效，有效期至[{licenseExpireTime.ToString("yyyy-MM-dd HH:mm:ss")}]",
                                }
                            );
                        else
                            list.Add(
                                new()
                                {
                                    Type = FieldType.MessageBox,
                                    Name = "验证",
                                    Description = $"授权码无效!",
                                }
                            );
                    }
                }
            }
            else if (request.IsFieldIdsMatch(groupKey, BTN_UPDATE_LICENSE))
            {
                updateLicense(licenseCode);
                list.Add(
                    new()
                    {
                        Type = FieldType.MessageBox,
                        Name = "成功",
                        Description = $"授权码更新成功!"
                    }
                );
            }
        }
        list.AddRange([
            new()
            {
                Name = "机器码",
                Type = FieldType.InputText,
                Input_ReadOnly = true,
                Value = LicenseUtils.GetMachineId()
            },
            new()
            {
                Id = TXT_LICENSE,
                Name = "授权码",
                Type = FieldType.InputTextArea,
                InputTextArea_Rows = 12,
                Value = licenseCode
            },
            new()
            {
                Id = BTN_CHECK_LICENSE,
                Name = "验证",
                Type = FieldType.Button,
                MarginBottom = 2
            }
        ]);
        if (isReadOnly)
        {
            list.Add(new()
            {
                Id = BTN_UPDATE_LICENSE,
                Name = "更新",
                Type = FieldType.Button,
                MarginLeft = 2,
                MarginBottom = 2
            });
        }
        return new FieldForGet()
        {
            Id = groupKey,
            Type = FieldType.ContainerGroup,
            Name = groupName,
            Children = list
        };
    }
}
