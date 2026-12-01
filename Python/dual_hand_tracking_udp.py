
import cv2
import mediapipe as mp
import socket

# ==========================================
# KONFIGURASI UDP
# ==========================================

UNITY_IP = "127.0.0.1"

PLAYER1_PORT = 5052
PLAYER2_PORT = 5053

udp_socket = socket.socket(
    socket.AF_INET,
    socket.SOCK_DGRAM
)

# ==========================================
# MEDIAPIPE
# ==========================================

mp_hands = mp.solutions.hands
mp_drawing = mp.solutions.drawing_utils

def open_camera():
    for idx in (1, 0):
        cap = cv2.VideoCapture(idx, cv2.CAP_DSHOW)
        if cap.isOpened():
            cap.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
            cap.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
            cap.set(cv2.CAP_PROP_FPS, 60)
            cap.set(cv2.CAP_PROP_BUFFERSIZE, 1)
            success, _ = cap.read()
            if success:
                print(f"Webcam aktif pada indeks {idx}.")
                return cap
            cap.release()
    return None


camera = open_camera()

if camera is None:
    print("Webcam tidak dapat dibuka!")
    exit()

WINDOW_NAME = "Air Hockey - Dual Hand UDP"
cv2.namedWindow(WINDOW_NAME, cv2.WINDOW_NORMAL)
cv2.resizeWindow(WINDOW_NAME, 960, 540)

# Margin aktif agar tangan tidak perlu sampai ujung frame kamera
Y_MIN, Y_MAX = 0.10, 0.90
P1_X_MIN, P1_X_MAX = 0.05, 0.45
P2_X_MIN, P2_X_MAX = 0.55, 0.95


def normalize_range(value, min_val, max_val):
    if max_val <= min_val:
        return 0.5
    return max(0.0, min(1.0, (value - min_val) / (max_val - min_val)))


print("Dual Hand Tracking UDP aktif.")
print("Player 1: UDP 5052")
print("Player 2: UDP 5053")
print("Tekan Q untuk keluar.")

try:
    with mp_hands.Hands(
    static_image_mode=False,
    max_num_hands=2,
    model_complexity=0,
    min_detection_confidence=0.5,
    min_tracking_confidence=0.5
    ) as hands:

        while True:

            success, frame = camera.read()

            if not success:
                print("Gagal membaca webcam.")
                break

            frame = cv2.flip(frame, 1)

            height, width, _ = frame.shape

            rgb_frame = cv2.cvtColor(
                frame,
                cv2.COLOR_BGR2RGB
            )

            results = hands.process(rgb_frame)

            p1_sent = False
            p2_sent = False
            detected_count = 0

            if results.multi_hand_landmarks:

                for hand_landmarks in results.multi_hand_landmarks:

                    # Landmark 9 (middle finger MCP / telapak tengah) lebih stabil dari pergelangan tangan
                    palm = hand_landmarks.landmark[9]

                    raw_x = max(0.0, min(1.0, palm.x))
                    raw_y = max(0.0, min(1.0, palm.y))

                    pixel_x = int(raw_x * width)
                    pixel_y = int(raw_y * height)

                    # Zona kiri (x < 0.5) = Player 1, zona kanan (x >= 0.5) = Player 2
                    if raw_x < 0.5:
                        if p1_sent:
                            continue
                        p1_sent = True
                        norm_x = normalize_range(raw_x, P1_X_MIN, P1_X_MAX)
                        player_name = "PLAYER 1"
                        port = PLAYER1_PORT
                        color = (255, 100, 0)
                    else:
                        if p2_sent:
                            continue
                        p2_sent = True
                        norm_x = normalize_range(raw_x, P2_X_MIN, P2_X_MAX)
                        player_name = "PLAYER 2"
                        port = PLAYER2_PORT
                        color = (0, 80, 255)

                    norm_y = normalize_range(raw_y, Y_MIN, Y_MAX)
                    detected_count += 1

                    # Format pesan: x,y
                    message = f"{norm_x:.5f},{norm_y:.5f}"

                    udp_socket.sendto(
                        message.encode("utf-8"),
                        (UNITY_IP, port)
                    )

                    mp_drawing.draw_landmarks(
                        frame,
                        hand_landmarks,
                        mp_hands.HAND_CONNECTIONS
                    )

                    cv2.circle(
                        frame,
                        (pixel_x, pixel_y),
                        12,
                        color,
                        -1
                    )

                    cv2.putText(
                        frame,
                        player_name,
                        (pixel_x - 50, pixel_y - 25),
                        cv2.FONT_HERSHEY_SIMPLEX,
                        0.8,
                        color,
                        2
                    )

            # Garis pemisah zona Player 1 (kiri) dan Player 2 (kanan)
            cv2.line(frame, (width // 2, 0), (width // 2, height), (200, 200, 200), 2)

            # Status kamera
            cv2.putText(
                frame,
                f"Hands Detected: {detected_count}/2",
                (20, 40),
                cv2.FONT_HERSHEY_SIMPLEX,
                0.8,
                (0, 255, 0),
                2
            )

            cv2.imshow(
                WINDOW_NAME,
                frame
            )

            if cv2.waitKey(1) & 0xFF == ord("q"):
                break

finally:
    camera.release()
    cv2.destroyAllWindows()
    udp_socket.close()

    print("Dual Hand Tracking UDP dihentikan.")
