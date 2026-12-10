const net = require("node:net");
const { spawn } = require("node:child_process");

const port = Number(process.argv[2]);
const address = process.argv[3];
if (!Number.isInteger(port) || port < 1024 || port > 65535 || net.isIP(address) !== 4) {
    throw new Error("Expected a local port and the connector's Tailscale IPv4 address.");
}

const server = net.createServer(socket => {
    const connection = spawn("docker", [
        "exec", "-i", "mdms-private-access", "tailscale", "nc", address, "443"
    ], { windowsHide: true, stdio: ["pipe", "pipe", "ignore"] });

    socket.pipe(connection.stdin);
    connection.stdout.pipe(socket);
    connection.stdin.on("error", () => socket.destroy());
    connection.on("error", () => socket.destroy());
    connection.on("exit", () => socket.end());
    socket.on("error", () => socket.destroy());
    socket.on("close", () => connection.kill());
});

server.listen(port, "127.0.0.1");
