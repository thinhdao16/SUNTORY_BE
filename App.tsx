import { useEffect, useState } from 'react'
import * as signalR from "@microsoft/signalr"
import './App.css'

function App() {
  const [isConnected, setIsConnected] = useState(false)
  const [messages, setMessages] = useState<object[]>([])
  const [streamingMessage, setStreamingMessage] = useState<string>('')
  const [isStreaming, setIsStreaming] = useState(false)
  const [streamingMessages, setStreamingMessages] = useState<{id: string, content: string, isComplete: boolean}[]>([])
  const [connection, setConnection] = useState<signalR.HubConnection | null>(null)

  useEffect(() => {
    const linkBE = "http://localhost:5209"

    // Tạo kết nối SignalR
    const newConnection = new signalR.HubConnectionBuilder()
      .withUrl(linkBE + "/chatHub", {
        accessTokenFactory: () => localStorage.getItem("token") || "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJWaW5oIDEgTGUiLCJlbWFpbCI6InppbmdsZWVuZ0BnbWFpbC5jb20iLCJ1aWQiOiIxIiwidU9yZ2FuaXphdGlvbiI6IjEiLCJ1T3JnYW5pemF0aW9uUm9sZSI6IjEwIiwidXR5cGUiOiI3NSIsImV4cCI6MTc1MDc0MTQ5MiwiaXNzIjoiZGV2ZWxvcG1lbnRAaG9uZ3RoYWl4LmNvbSIsImF1ZCI6Imhvbmd0aGFpeF9sYW5kbWFyazhfZGV2In0.h7RGN1R7SXkp6QwCMF-i2LEfxUSu3l7jSwR4zDvDfsc"
      })
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: () => {
          // Luôn luôn thử kết nối lại mỗi 5 giây
          return 5000;
        }
      })
      .build()

    // Khởi tạo kết nối
    const startConnection = async () => {
      try {
        await newConnection.start()
        console.log("SignalR Connected")
        setIsConnected(true)
        setConnection(newConnection)
        
        // Join chat
        const deviceId = "a3f2c1e7-9d48-4b71-a5e0-8f2bd98712a3"
        await newConnection.invoke("JoinChatRoom", deviceId)
        console.log("Joined chat room")
        
        // Lắng nghe tin nhắn thường
        newConnection.on("ReceiveMessage", (message: object) => {
          console.log("New message:", message)
          setMessages(prev => [...prev, message])
        })

        // ===========================================
        // STREAMING MESSAGE LISTENERS
        // ===========================================
        
        // Bắt đầu stream
        newConnection.on("StartMessageStream", () => {
          console.log("🟢 Stream started")
          const streamId = Date.now().toString()
          setIsStreaming(true)
          setStreamingMessage('')
          setStreamingMessages(prev => [...prev, {
            id: streamId,
            content: '',
            isComplete: false
          }])
        })

        // Nhận chunk message
        newConnection.on("ReceiveMessageChunk", (chunk: string) => {
          console.log("📝 Received chunk:", chunk)
          setStreamingMessage(prev => prev + chunk)
          setStreamingMessages(prev => {
            const newMessages = [...prev]
            if (newMessages.length > 0) {
              const lastMessage = newMessages[newMessages.length - 1]
              if (!lastMessage.isComplete) {
                lastMessage.content += chunk
              }
            }
            return newMessages
          })
        })

        // Kết thúc stream
        newConnection.on("EndMessageStream", () => {
          console.log("🔴 Stream ended")
          setIsStreaming(false)
          setStreamingMessages(prev => {
            const newMessages = [...prev]
            if (newMessages.length > 0) {
              const lastMessage = newMessages[newMessages.length - 1]
              lastMessage.isComplete = true
            }
            return newMessages
          })
        })

        // Lỗi stream
        newConnection.on("StreamError", (error: string) => {
          console.log("❌ Stream error:", error)
          setIsStreaming(false)
          setStreamingMessages(prev => {
            const newMessages = [...prev]
            if (newMessages.length > 0) {
              const lastMessage = newMessages[newMessages.length - 1]
              lastMessage.content += `\n[ERROR: ${error}]`
              lastMessage.isComplete = true
            }
            return newMessages
          })
        })
        
        // Xử lý khi socket bị đóng
        newConnection.onclose((error) => {
          console.log("🔴 SignalR Connection Closed", error)
          setIsConnected(false)
          setConnection(null)
          if (error) {
            console.error("Connection closed with error:", error)
          } else {
            console.log("Connection closed gracefully")
          }
        })
        
        // Xử lý khi đang reconnecting
        newConnection.onreconnecting((error) => {
          console.log("🔄 SignalR Reconnecting...", error)
          setIsConnected(false)
          if (error) {
            console.warn("Reconnecting due to error:", error)
          }
        })
        
        // Xử lý khi reconnect thành công
        newConnection.onreconnected((connectionId) => {
          console.log("🟢 SignalR Reconnected successfully", connectionId)
          setIsConnected(true)
          setConnection(newConnection)
          
          // Join lại chat room sau khi reconnect
          newConnection.invoke("JoinChatRoom", deviceId)
            .then(() => console.log("Rejoined chat room after reconnection"))
            .catch(err => console.error("Failed to rejoin chat room:", err))
        })
        
      } catch (error) {
        console.error("SignalR Connection Error:", error)
        setIsConnected(false)
        setConnection(null)
      }
    }

    startConnection()

    // Cleanup khi component unmount
    return () => {
      if (newConnection) {
        newConnection.stop()
        console.log("SignalR Disconnected")
      }
    }
  }, [])

  // Xóa streaming messages
  const clearStreamingMessages = () => {
    setStreamingMessages([])
    setStreamingMessage('')
  }

  return (
    <>
      <div style={{ padding: '20px' }}>
        <h1>SignalR React Demo - Chat Streaming</h1>
        <div>
          <p>Trạng thái kết nối: {isConnected ? '✅ Đã kết nối' : '❌ Chưa kết nối'}</p>
          <p>Đang streaming: {isStreaming ? '🔄 Có' : '⏹️ Không'}</p>
        </div>

        {/* Buttons */}
        <div style={{ marginTop: '20px', marginBottom: '20px' }}>
          <button 
            onClick={clearStreamingMessages}
            style={{
              padding: '10px 20px',
              backgroundColor: '#f44336',
              color: 'white',
              border: 'none',
              borderRadius: '5px',
              cursor: 'pointer'
            }}
          >
            🗑️ Xóa Streaming Messages
          </button>
        </div>

        {/* Streaming Messages */}
        <div style={{ marginTop: '20px' }}>
          <h3>💬 Streaming Messages:</h3>
          <div style={{ 
            border: '2px solid #2196F3', 
            padding: '15px', 
            minHeight: '150px',
            backgroundColor: '#f8f9fa',
            borderRadius: '8px'
          }}>
            {streamingMessages.length === 0 ? (
              <p style={{ color: '#666', fontStyle: 'italic' }}>Chưa có streaming message nào...</p>
            ) : (
              streamingMessages.map((msg) => (
                <div key={msg.id} style={{ 
                  marginBottom: '15px', 
                  padding: '12px',
                  backgroundColor: msg.isComplete ? '#e8f5e8' : '#fff3cd',
                  border: `2px solid ${msg.isComplete ? '#28a745' : '#ffc107'}`,
                  borderRadius: '8px',
                  position: 'relative'
                }}>
                  <div style={{
                    position: 'absolute',
                    top: '5px',
                    right: '10px',
                    fontSize: '12px',
                    color: msg.isComplete ? '#28a745' : '#856404',
                    fontWeight: 'bold'
                  }}>
                    {msg.isComplete ? '✅ Hoàn thành' : '🔄 Đang stream...'}
                  </div>
                  <pre style={{ 
                    margin: 0, 
                    fontFamily: '"Segoe UI", Tahoma, Geneva, Verdana, sans-serif', 
                    fontSize: '14px',
                    whiteSpace: 'pre-wrap',
                    wordBreak: 'break-word',
                    lineHeight: '1.5'
                  }}>
                    {msg.content}
                    {!msg.isComplete && <span style={{ 
                      animation: 'blink 1s infinite',
                      color: '#007bff',
                      fontWeight: 'bold'
                    }}>|</span>}
                  </pre>
                </div>
              ))
            )}
          </div>
        </div>
        
        {/* Regular Messages */}
        <div style={{ marginTop: '20px' }}>
          <h3>📨 Tin nhắn thường:</h3>
          <div style={{ 
            border: '1px solid #ccc', 
            padding: '10px', 
            minHeight: '200px',
            backgroundColor: '#f9f9f9'
          }}>
            {messages.length === 0 ? (
              <p style={{ color: '#666' }}>Chưa có tin nhắn nào...</p>
            ) : (
              messages.map((message, index) => (
                <div key={index} style={{ 
                  marginBottom: '10px', 
                  padding: '10px',
                  backgroundColor: '#f0f0f0',
                  borderRadius: '5px',
                  border: '1px solid #ddd'
                }}>
                  <pre style={{ 
                    margin: 0, 
                    fontFamily: 'monospace', 
                    fontSize: '12px',
                    whiteSpace: 'pre-wrap',
                    wordBreak: 'break-word'
                  }}>
                    {JSON.stringify(message, null, 2)}
                  </pre>
                </div>
              ))
            )}
          </div>
        </div>

        {/* CSS Animation */}
        <style>
          {`
            @keyframes blink {
              0%, 50% { opacity: 1; }
              51%, 100% { opacity: 0; }
            }
          `}
        </style>
      </div>
    </>
  )
}

export default App
