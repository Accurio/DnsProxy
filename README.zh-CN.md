# Dns Proxy: DNS代理

[English](README.md)

这是一个简单的DNS代理服务，它可以根据DNS查询类型（例如A记录和AAAA记录）将查询转发到不同的上游DNS服务器。

该项目可以解决在IPv4+IPv6双栈混合ISP网络环境下，需要为不同IP协议的地址解析使用不同DNS服务器的问题。例如，可以使用IPv4的ISP提供的DNS服务器来解析A记录，同时使用IPv6的ISP的DNS服务器来解析AAAA记录。

## 特性

* **按记录类型转发**: 根据查询的记录类型（`A`、`AAAA`等）将请求转发到指定的DNS服务器。
* **配置简单**: 通过`appsettings.json`文件即可轻松配置DNS服务器。
* **自包含部署**: 可以发布为单个可执行文件，无需安装.NET运行时。
* **Windows服务**: 可以作为Windows服务在后台持续运行。

## 配置

通过修改`appsettings.json`文件来配置DNS服务器。

配置位于`DnsProxy:Forwarders`节点下，它是一个字典，键为DNS记录类型（不区分大小写），值为一个或多个DNS服务器的IP地址列表。`Any`键用于配置一个默认的DNS服务器，当没有为特定查询类型配置服务器时，将使用该服务器。

### 示例

```json
{
  "DnsProxy": {
    "Forwarders": {
      "Any": ["223.5.5.5", "223.6.6.6"],
      "AAAA": ["2400:3200::1", "2400:3200:baba::1"]
    }
  }
}
```

在此示例中：
* 所有`AAAA`记录的查询将被转发到`2400:3200::1`或`2400:3200:baba::1`（阿里云DNS）。
* 所有其他类型的查询将被转发到`223.5.5.5`或`223.6.6.6`（阿里云DNS）。

## 运行

### 作为控制台应用运行

直接执行`DnsProxy.exe`。关闭控制台窗口即可停止服务。

### 作为Windows服务运行

可以使用`sc.exe`命令来安装和管理服务。以管理员身份运行命令提示符或PowerShell，执行以下命令。

#### 安装服务

```shell
sc.exe create DnsProxy binPath= <%ProgramFiles%\DnsProxy.exe> start= auto
```
请将`<%ProgramFiles%\DnsProxy.exe>`替换为 `DnsProxy.exe`的实际绝对路径。

#### 启动服务

```shell
sc.exe start DnsProxy
```

#### 停止服务

```shell
sc.exe stop DnsProxy
```

#### 删除服务

```shell
sc.exe delete DnsProxy
```

## 构建

可以使用`dotnet`来构建项目。

```shell
dotnet publish
```

该命令将在`bin\Release\net10.0\publish`目录下生成一个独立的`DnsProxy.exe`可执行文件和`appsettings.json`配置文件。
