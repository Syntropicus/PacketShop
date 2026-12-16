import socket
import json
import threading
from pathlib import Path

HOST = '0.0.0.0'
PORT_MENSAJES = 8080
PORT_AVISOS = 8081

BASE_DIR = Path(__file__).resolve().parent
JSON_PATH = BASE_DIR.parent / "ImboxJson" / "Buzon.json"
file_lock = threading.Lock()
subscribers: list[socket.socket] = []
subscribers_lock = threading.Lock()


def load_messages(file_path: Path = JSON_PATH) -> list[dict]:
    if file_path.exists() and file_path.stat().st_size > 0:
        with open(file_path, "r", encoding="utf-8") as f:
            data = json.load(f)
        if isinstance(data, list):
            return data
    return []


def broadcast_messages(messages: list[dict]):
    payload = (json.dumps(messages, ensure_ascii=False) + "\n").encode("utf-8")
    dead_sockets: list[socket.socket] = []

    with subscribers_lock:
        for sock in subscribers:
            try:
                sock.sendall(payload)
            except OSError:
                dead_sockets.append(sock)

        for sock in dead_sockets:
            subscribers.remove(sock)
            try:
                sock.close()
            except OSError:
                pass


def append_to_json(message: dict | list, file_path: Path = JSON_PATH):
    with file_lock:
        messages = load_messages(file_path)
        if isinstance(message, list):
            messages.extend(message)
        else:
            messages.append(message)

        with open(file_path, "w", encoding="utf-8") as f:
            json.dump(messages, f, indent=2, ensure_ascii=False)

        snapshot = list(messages)

    # Notifica a los clientes de C# conectados al puerto 8081
    broadcast_messages(snapshot)


def read_json_line(conn: socket.socket) -> dict | list:
    buffer = bytearray()
    while True:
        chunk = conn.recv(1024)
        if not chunk:
            raise ConnectionError("El cliente se desconectó antes de terminar de mandar la información.")
        idx = chunk.find(b'\n')
        if idx != -1:
            buffer.extend(chunk[:idx])
            break
        buffer.extend(chunk)
    return json.loads(buffer.decode("utf-8"))


def handle_message_client(conn: socket.socket, addr):
    with conn:
        data = read_json_line(conn)
        append_to_json(data)


def handle_subscriber_client(conn: socket.socket, addr):
    # Al conectarse, le mandamos de inmediato el buzón actual
    initial = (json.dumps(load_messages(), ensure_ascii=False) + "\n").encode("utf-8")
    try:
        conn.sendall(initial)
    except OSError:
        conn.close()
        return

    with subscribers_lock:
        subscribers.append(conn)


def accept_loop(port: int, handler):
    with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as s:
        s.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        s.bind((HOST, port))
        s.listen()
        print(f"Escuchando en {HOST}:{port}...")
        while True:
            conn, addr = s.accept()
            threading.Thread(target=handler, args=(conn, addr), daemon=True).start()

threading.Thread(target=accept_loop, args=(PORT_MENSAJES, handle_message_client), daemon=True).start()
accept_loop(PORT_AVISOS, handle_subscriber_client)