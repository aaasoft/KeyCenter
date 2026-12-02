using System.Diagnostics;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.Versioning;
using System.Text;

namespace KeyCenter.Core.Utils
{
    public class LicenseUtils
    {
        private static string[] ignoreNetworkInterfaceDescriptionPrefixs = ["docker", "veth"];
        private static string[] ignoreNetworkInterfaceDescriptions = ["VirtualBox", "VMware", "Virtual", "Bluetooth", "Mobile", "Xiaomi"];

        [SupportedOSPlatform("windows")]
        private static string QueryWmi(string path, string property)
        {
            var list = new List<string>();
            using (var managementClass = new ManagementClass(path))
            {
                foreach (var managementObject in managementClass.GetInstances())
                {
                    using (managementObject)
                    {
                        var v = managementObject[property]?.ToString();
                        if (string.IsNullOrEmpty(v))
                            continue;
                        list.Add(v);
                    }
                }
            }
            return string.Join(',', list);
        }

        /// <summary>
        /// 获取CPU序列号
        /// </summary>
        /// <returns></returns>
        public static string GetCpuSerial()
        {
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    return QueryWmi("Win32_Processor","ProcessorId");
                }
                else
                {
                    var file = "/proc/cpuinfo";
                    if (File.Exists(file))
                    {
                        var lines = File.ReadAllLines(file);
                        foreach (var line in lines)
                        {
                            if (string.IsNullOrEmpty(line))
                                continue;
                            var strs = line.Split(':', StringSplitOptions.RemoveEmptyEntries);
                            if (strs.Length < 2)
                                continue;
                            var key = strs[0].Trim();
                            var value = strs[1].Trim();
                            if (key == "Serial")
                                return value;
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        public static string GetBoardSerial()
        {
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    return QueryWmi("Win32_BaseBoard","SerialNumber");
                }
                else
                {
                    var file = "/sys/class/dmi/id/board_serial";
                    if (File.Exists(file))
                        return File.ReadAllText(file).Trim();
                }
            }
            catch { }
            return null;
        }

        public static string GetDiskSerial()
        {
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    return QueryWmi("Win32_DiskDrive","SerialNumber");
                }
                else
                {
                    var psi = new ProcessStartInfo("lsblk", "-d -o SERIAL")
                    {
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        RedirectStandardInput = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };
                    var process = Process.Start(psi);
                    process.WaitForExit();
                    if (process.ExitCode == 0)
                    {
                        var output = process.StandardOutput.ReadToEnd();
                        var lines = output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
                        if (lines.Length >= 2)
                            return string.Join(',', lines.Skip(1));
                    }
                }
            }
            catch { }
            return null;
        }

        public static string GetHardwareInfo()
        {
            var list = new List<string>();
            //CPU序列号
            var cpuSerial = GetCpuSerial();
            if (!string.IsNullOrEmpty(cpuSerial))
                list.Add(cpuSerial);
            //主板序列号
            var boardSerial = GetBoardSerial();
            if (!string.IsNullOrEmpty(boardSerial))
                list.Add(boardSerial);
            //磁盘序列号
            var diskSerial = GetDiskSerial();
            if (!string.IsNullOrEmpty(diskSerial))
                list.Add(diskSerial);
            //如果硬件信息少于2，则添加网卡信息
            if (list.Count < 2)
            {
                var sb = new StringBuilder();
                NetworkInterface[] nis = NetworkInterface.GetAllNetworkInterfaces()
                .OrderBy(t => t.Description)
                .ToArray();
                foreach (NetworkInterface ni in nis)
                {
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback
                        || ni.NetworkInterfaceType == NetworkInterfaceType.Ppp
                        || ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel
                        || ignoreNetworkInterfaceDescriptions.Any(t => ni.Description.Contains(t))
                        || ignoreNetworkInterfaceDescriptionPrefixs.Any(t => ni.Description.StartsWith(t)))
                        continue;
                    if (ni.GetPhysicalAddress() == PhysicalAddress.None)
                        continue;
                    var macAddress = ni.GetPhysicalAddress().ToString();
                    sb.Append(macAddress + "->" + ni.Description + ";");
                }
                list.Add(sb.ToString());
            }
            return string.Join(Environment.NewLine, list);
        }

        private static string machineId;
        /// <summary>
        /// 获取机器码
        /// </summary>
        /// <returns></returns>
        /// <exception cref="ApplicationException"></exception>
        public static string GetMachineId()
        {
            if (string.IsNullOrEmpty(machineId))
            {
                var text = GetHardwareInfo();
                if (string.IsNullOrEmpty(text))
                    throw new ApplicationException("Cann't found any hardware info.");
                machineId = Md5Utils.ComputeMD5Hash(text);
            }
            return machineId;
        }

        /// <summary>
        /// 验证Key的有效性
        /// </summary>
        public static bool VerifyKey(string productName, string key, string publicKeyString, ref DateTime expireTime)
        {
            try
            {
                var license = new License(productName, key, publicKeyString);
                expireTime = license.ExpirationTime;
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
