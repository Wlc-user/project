const express = require('express');
const http = require('http');
const WebSocket = require('ws');
const { spawn } = require('child_process');
const path = require('path');

const app = express();
const server = http.createServer(app);
const wss = new WebSocket.Server({ server });

app.use(express.static('public'));

// C#进程
let csharpProcess = null;
let csharpStdin = null;

function startCSharp() {
    csharpProcess = spawn('dotnet', ['run', '--project', 
        '../AeroCombatGame/AeroCombatGame.csproj', '--web']);
    csharpStdin = csharpProcess.stdin;
    
    csharpProcess.stdout.on('data', (data) => {
        const lines = data.toString().split('\n');
        for (const line of lines) {
            if (line.startsWith('DATA:')) {
                const json = line.substring(5);
                wss.clients.forEach(client => {
                    if (client.readyState === WebSocket.OPEN) {
                        client.send(JSON.stringify({ type: 'state', data: JSON.parse(json) }));
                    }
                });
            }
        }
    });
}

wss.on('connection', (ws) => {
    console.log('客户端已连接');
    
    ws.on('message', (message) => {
        const msg = JSON.parse(message);
        
        if (msg.type === 'input') {
            // 转发键盘输入到C#
            if (csharpStdin && csharpStdin.writable) {
                csharpStdin.write(msg.key + '\n');
            }
        }
    });
});

startCSharp();

server.listen(8080, () => {
    console.log('AeroWeb running at http://localhost:8080');
});
