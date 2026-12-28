
import { useState, useEffect, useRef, useCallback } from 'react';
import './App.css';

const API_BASE_URL = 'https://localhost:7118/api/AI';
const AUTH_API_URL = 'https://localhost:7118/api/Auth';

function App() {
    // Authentication state
    const [token, setToken] = useState(
        () => sessionStorage.getItem('jwtToken')
    );

    const [isRegistering, setIsRegistering] = useState(false);
    const [fullName, setFullName] = useState('');
    const [email, setEmail] = useState('');
    const [password, setPassword] = useState('');
    const [confirmPassword, setConfirmPassword] = useState('');

    const [loginLoading, setLoginLoading] = useState(false);
    const [loginError, setLoginError] = useState('');
    const [successMessage, setSuccessMessage] = useState('');

    // Chat state
    const [conversations, setConversations] = useState([]);
    const [activeConversationId, setActiveConversationId] = useState(null);
    const [isDraftChat, setIsDraftChat] = useState(true);
    const [question, setQuestion] = useState('');
    const [loadingConversationId, setLoadingConversationId] = useState(null);
    const [isLoadingConversations, setIsLoadingConversations] = useState(false);
    const [isCreatingChat, setIsCreatingChat] = useState(false);
    const [error, setError] = useState('');

    const chatBodyRef = useRef(null);
    const inputRef = useRef(null);

    const activeConversation = conversations.find(
        conversation => conversation.id === activeConversationId
    );

    // Logout
    const handleLogout = () => {
        sessionStorage.removeItem('jwtToken');

        setToken(null);
        setConversations([]);
        setActiveConversationId(null);
        setIsDraftChat(true);
        setQuestion('');
        setError('');
        setPassword('');
        setConfirmPassword('');
        setEmail('');
        setFullName('');
    };

    // Add JWT token to every protected API request
    const authenticatedFetch = useCallback(
        async (url, options = {}) => {
            const response = await fetch(url, {
                ...options,
                headers: {
                    ...options.headers,
                    Authorization: `Bearer ${token}`
                }
            });

            if (response.status === 401) {
                handleLogout();
                throw new Error(
                    'Your session has expired. Please log in again.'
                );
            }

            return response;
        },
        [token]
    );

    // Registration
    const handleRegister = async (event) => {
        event.preventDefault();

        setLoginError('');
        setSuccessMessage('');

        if (!fullName.trim() || !email.trim() || !password) {
            setLoginError('Please fill in all required fields.');
            return;
        }

        if (password !== confirmPassword) {
            setLoginError('Passwords do not match.');
            return;
        }

        if (password.length < 8) {
            setLoginError('Password must contain at least 8 characters.');
            return;
        }

        try {
            setLoginLoading(true);

            const response = await fetch(`${AUTH_API_URL}/Register`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    fullName: fullName.trim(),
                    email: email.trim(),
                    password: password
                })
            });

            const data = await response.json();

            if (!response.ok) {
                const errorMessage =
                    data.message ||
                    (data.errors && data.errors.join(' ')) ||
                    'Registration failed. Please try again.';

                throw new Error(errorMessage);
            }

            setSuccessMessage(
                'Registration successful! Please log in with your new account.'
            );

            setIsRegistering(false);
            setPassword('');
            setConfirmPassword('');
            setFullName('');

        } catch (error) {
            console.error('Registration error:', error);
            setLoginError(error.message);
        } finally {
            setLoginLoading(false);
        }
    };

    // Login
    const handleLogin = async (event) => {
        event.preventDefault();

        setLoginError('');
        setSuccessMessage('');

        if (!email.trim() || !password) {
            setLoginError('Please enter email and password.');
            return;
        }

        try {
            setLoginLoading(true);

            const response = await fetch(`${AUTH_API_URL}/Login`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    email: email.trim(),
                    password: password
                })
            });

            const data = await response.json();

            if (!response.ok) {
                throw new Error(
                    data.message || 'Invalid email or password.'
                );
            }

            const receivedToken =
                data.token || data.accessToken || data.jwtToken;

            if (!receivedToken) {
                throw new Error('JWT token was not returned by the API.');
            }

            sessionStorage.setItem('jwtToken', receivedToken);
            setToken(receivedToken);
            setPassword('');

        } catch (error) {
            console.error('Login error:', error);
            setLoginError(error.message);
        } finally {
            setLoginLoading(false);
        }
    };

    // Load messages for a selected conversation
    const loadMessages = useCallback(async (conversationId) => {
        try {
            const response = await authenticatedFetch(
                `${API_BASE_URL}/Conversations/${encodeURIComponent(conversationId)}/Messages`
            );

            if (!response.ok) {
                throw new Error('Unable to load messages.');
            }

            const data = await response.json();

            const messages = data.map(message => ({
                id: message.messageId,
                sender: message.sender,
                text: message.text,
                createdAt: message.createdAt
            }));

            setConversations(previous =>
                previous.map(conversation =>
                    conversation.id === conversationId
                        ? { ...conversation, messages }
                        : conversation
                )
            );
        } catch (error) {
            console.error('Load messages error:', error);
            setError(error.message);
        }
    }, [authenticatedFetch]);

    // Load conversations after successful login
    useEffect(() => {
        if (!token) {
            //setIsLoadingConversations(false);
            return;
        }

        const loadConversations = async () => {
            try {
                setIsLoadingConversations(true);
                setError('');

                const response = await authenticatedFetch(
                    `${API_BASE_URL}/Conversations`
                );

                if (!response.ok) {
                    throw new Error('Unable to load conversations.');
                }

                const data = await response.json();

                const savedConversations = data.map(conversation => ({
                    id: conversation.conversationId,
                    title: conversation.title,
                    createdAt: conversation.createdAt,
                    updatedAt: conversation.updatedAt,
                    messages: []
                }));

                setConversations(savedConversations);
                setActiveConversationId(null);
                setIsDraftChat(true);
                setQuestion('');

            } catch (error) {
                console.error('Load conversations error:', error);
                setError(error.message);
            } finally {
                setIsLoadingConversations(false);
            }
        };

        loadConversations();
    }, [token, authenticatedFetch]);

    // Scroll to latest message
    useEffect(() => {
        if (chatBodyRef.current) {
            chatBodyRef.current.scrollTo({
                top: chatBodyRef.current.scrollHeight,
                behavior: 'smooth'
            });
        }
    }, [activeConversation?.messages, loadingConversationId]);

    // Focus input
    useEffect(() => {
        if (token && !loadingConversationId && inputRef.current) {
            inputRef.current.focus();
        }
    }, [token, loadingConversationId, activeConversationId]);

    // Open a blank chat
    const handleNewChat = () => {
        if (loadingConversationId || isCreatingChat) {
            return;
        }

        setActiveConversationId(null);
        setIsDraftChat(true);
        setQuestion('');
        setError('');

        setTimeout(() => {
            inputRef.current?.focus();
        }, 100);
    };

    // Select an existing conversation
    const handleSelectConversation = async (conversationId) => {
        if (loadingConversationId || isCreatingChat) {
            return;
        }

        setActiveConversationId(conversationId);
        setIsDraftChat(false);
        setQuestion('');
        setError('');

        const selectedConversation = conversations.find(
            conversation => conversation.id === conversationId
        );

        if (
            selectedConversation &&
            selectedConversation.messages.length === 0
        ) {
            await loadMessages(conversationId);
        }
    };

    // Send question
    const handleSendMessage = async (event) => {
        event.preventDefault();

        const trimmedQuestion = question.trim();

        if (
            !trimmedQuestion ||
            loadingConversationId ||
            isCreatingChat
        ) {
            return;
        }

        setError('');
        setQuestion('');

        let conversationId = activeConversationId;

        try {
            // Create conversation when the first question is sent
            if (isDraftChat || !conversationId) {
                setIsCreatingChat(true);

                const createResponse = await authenticatedFetch(
                    `${API_BASE_URL}/Conversations`,
                    {
                        method: 'POST',
                        headers: {
                            'Content-Type': 'application/json'
                        },
                        body: JSON.stringify({
                            title: trimmedQuestion
                        })
                    }
                );

                if (!createResponse.ok) {
                    throw new Error('Unable to create conversation.');
                }

                const createdData = await createResponse.json();

                conversationId = createdData.conversationId;

                const newConversation = {
                    id: conversationId,
                    title: createdData.title,
                    messages: [],
                    createdAt: new Date().toISOString()
                };

                setConversations(previous => [
                    newConversation,
                    ...previous
                ]);

                setActiveConversationId(conversationId);
                setIsDraftChat(false);
                setIsCreatingChat(false);
            }

            const userMessage = {
                id: Date.now(),
                sender: 'user',
                text: trimmedQuestion,
                createdAt: new Date().toISOString()
            };

            setConversations(previous =>
                previous.map(conversation =>
                    conversation.id === conversationId
                        ? {
                            ...conversation,
                            messages: [
                                ...conversation.messages,
                                userMessage
                            ]
                        }
                        : conversation
                )
            );

            setLoadingConversationId(conversationId);

            // Send question to backend and Gemini
            const response = await authenticatedFetch(
                `${API_BASE_URL}/Ask`,
                {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json'
                    },
                    body: JSON.stringify({
                        conversationId: conversationId,
                        question: trimmedQuestion
                    })
                }
            );

            if (!response.ok) {
                const errorText = await response.text();
                throw new Error(
                    errorText || 'Unable to get AI response.'
                );
            }

            const data = await response.json();

            const botMessage = {
                id: Date.now() + 1,
                sender: 'bot',
                text: data.answer,
                createdAt: new Date().toISOString()
            };

            setConversations(previous =>
                previous.map(conversation =>
                    conversation.id === conversationId
                        ? {
                            ...conversation,
                            messages: [
                                ...conversation.messages,
                                botMessage
                            ]
                        }
                        : conversation
                )
            );

        } catch (error) {
            console.error('Send message error:', error);
            setError(error.message);
        } finally {
            setIsCreatingChat(false);
            setLoadingConversationId(null);

            setTimeout(() => {
                inputRef.current?.focus();
            }, 100);
        }
    };

    // Handle Enter key
    const handleKeyDown = (event) => {
        if (event.key === 'Enter' && !event.shiftKey) {
            event.preventDefault();
            handleSendMessage(event);
        }
    };

    // Login and Registration screens
    if (!token) {
        return (
            <div className="app-container">
                <main className="chat-container">
                    <div className="welcome-screen">
                        <h1>AI Healthcare Assistant</h1>

                        <p>
                            {isRegistering
                                ? 'Create your account to get started.'
                                : 'Please log in to access your healthcare conversations.'}
                        </p>

                        <form
                            onSubmit={
                                isRegistering
                                    ? handleRegister
                                    : handleLogin
                            }
                            style={{
                                maxWidth: '380px',
                                margin: '30px auto',
                                display: 'flex',
                                flexDirection: 'column',
                                gap: '15px'
                            }}
                        >
                            {isRegistering && (
                                <input
                                    type="text"
                                    placeholder="Full Name"
                                    value={fullName}
                                    onChange={event =>
                                        setFullName(event.target.value)
                                    }
                                    maxLength={100}
                                    required
                                    style={{
                                        padding: '14px',
                                        borderRadius: '8px',
                                        border: '1px solid #ccc'
                                    }}
                                />
                            )}

                            <input
                                type="email"
                                placeholder="Email address"
                                value={email}
                                onChange={event =>
                                    setEmail(event.target.value)
                                }
                                required
                                style={{
                                    padding: '14px',
                                    borderRadius: '8px',
                                    border: '1px solid #ccc'
                                }}
                            />

                            <input
                                type="password"
                                placeholder="Password"
                                value={password}
                                onChange={event =>
                                    setPassword(event.target.value)
                                }
                                minLength={isRegistering ? 8 : undefined}
                                required
                                style={{
                                    padding: '14px',
                                    borderRadius: '8px',
                                    border: '1px solid #ccc'
                                }}
                            />

                            {isRegistering && (
                                <input
                                    type="password"
                                    placeholder="Confirm Password"
                                    value={confirmPassword}
                                    onChange={event =>
                                        setConfirmPassword(event.target.value)
                                    }
                                    minLength={8}
                                    required
                                    style={{
                                        padding: '14px',
                                        borderRadius: '8px',
                                        border: '1px solid #ccc'
                                    }}
                                />
                            )}

                            {loginError && (
                                <div className="error-message">
                                    {loginError}
                                </div>
                            )}

                            {successMessage && (
                                <div
                                    style={{
                                        color: '#146c43',
                                        backgroundColor: '#d1e7dd',
                                        padding: '12px',
                                        borderRadius: '8px',
                                        fontSize: '14px'
                                    }}
                                >
                                    {successMessage}
                                </div>
                            )}

                            <button
                                type="submit"
                                className="send-button"
                                disabled={loginLoading}
                            >
                                {loginLoading
                                    ? isRegistering
                                        ? 'Registering...'
                                        : 'Logging in...'
                                    : isRegistering
                                        ? 'Register'
                                        : 'Login'}
                            </button>

                            <p style={{ marginTop: '5px' }}>
                                {isRegistering
                                    ? 'Already have an account?'
                                    : "Don't have an account?"}

                                {' '}

                                <button
                                    type="button"
                                    onClick={() => {
                                        setIsRegistering(!isRegistering);
                                        setLoginError('');
                                        setSuccessMessage('');
                                        setPassword('');
                                        setConfirmPassword('');
                                    }}
                                    style={{
                                        background: 'none',
                                        border: 'none',
                                        color: '#12483e',
                                        fontWeight: 'bold',
                                        cursor: 'pointer',
                                        textDecoration: 'underline',
                                        fontSize: '15px'
                                    }}
                                >
                                    {isRegistering ? 'Login' : 'Register'}
                                </button>
                            </p>
                        </form>
                    </div>
                </main>
            </div>
        );
    }

    return (
        <div className="app-container">

            {/* Sidebar */}
            <aside className="sidebar">

                <div className="sidebar-header">
                    <h2>AI Healthcare</h2>
                </div>

                <button
                    className="new-chat-button"
                    onClick={handleNewChat}
                    disabled={loadingConversationId !== null || isCreatingChat}
                >
                    + New Chat
                </button>

                <div className="conversation-section">
                    <h3>Recent Conversations</h3>

                    {isLoadingConversations ? (
                        <p className="sidebar-message">
                            Loading conversations...
                        </p>
                    ) : conversations.length === 0 ? (
                        <p className="sidebar-message">
                            No conversations yet.
                        </p>
                    ) : (
                        <div className="conversation-list">
                            {conversations.map(conversation => (
                                <button
                                    key={conversation.id}
                                    className={`conversation-item ${activeConversationId === conversation.id
                                            ? 'active'
                                            : ''
                                        }`}
                                    onClick={() =>
                                        handleSelectConversation(conversation.id)
                                    }
                                >
                                    <span className="conversation-icon">
                                        💬
                                    </span>

                                    <span className="conversation-title">
                                        {conversation.title}
                                    </span>
                                </button>
                            ))}
                        </div>
                    )}
                </div>
            </aside>

            {/* Main Chat */}
            <main className="chat-container">

                {/* Header */}
                <header className="chat-header">
                    <div>
                        <h2>Healthcare Assistant</h2>
                        <p>
                            Your AI-powered health insurance assistant
                        </p>
                    </div>

                    <button
                        type="button"
                        onClick={handleLogout}
                        className="new-chat-button"
                    >
                        Logout
                    </button>
                </header>

                {/* Error */}
                {error && (
                    <div className="error-message">
                        {error}
                    </div>
                )}

                {/* Chat Body */}
                <div
                    className="chat-body"
                    ref={chatBodyRef}
                >
                    {!activeConversationId || !activeConversation ? (
                        <div className="welcome-screen">
                            <h1>How can I help you today?</h1>

                            <p>
                                Ask me about your health insurance coverage,
                                premiums, claims and benefits.
                            </p>
                        </div>
                    ) : activeConversation.messages.length === 0 ? (
                        <div className="welcome-screen">
                            <h1>How can I help you today?</h1>

                            <p>
                                Ask me about your health insurance coverage,
                                premiums, claims and benefits.
                            </p>
                        </div>
                    ) : (
                        <div className="messages-list">
                            {activeConversation.messages.map(message => (
                                <div
                                    key={message.id}
                                    className={`message-row ${message.sender === 'user'
                                            ? 'user-row'
                                            : 'bot-row'
                                        }`}
                                >
                                    {message.sender === 'bot' && (
                                        <div className="message-avatar">
                                            AI
                                        </div>
                                    )}

                                    <div
                                        className={`message-bubble ${message.sender === 'user'
                                                ? 'user-message'
                                                : 'bot-message'
                                            }`}
                                    >
                                        {message.text}
                                    </div>

                                    {message.sender === 'user' && (
                                        <div className="message-avatar user-avatar">
                                            You
                                        </div>
                                    )}
                                </div>
                            ))}

                            {loadingConversationId === activeConversationId && (
                                <div className="message-row bot-row">
                                    <div className="message-avatar">
                                        AI
                                    </div>

                                    <div className="message-bubble bot-message typing-indicator">
                                        <span>.</span>
                                        <span>.</span>
                                        <span>.</span>
                                    </div>
                                </div>
                            )}
                        </div>
                    )}
                </div>

                {/* Input */}
                <footer className="chat-input-container">
                    <form
                        className="chat-input-form"
                        onSubmit={handleSendMessage}
                    >
                        <textarea
                            ref={inputRef}
                            value={question}
                            onChange={event =>
                                setQuestion(event.target.value)
                            }
                            onKeyDown={handleKeyDown}
                            placeholder="Ask your healthcare question..."
                            rows="1"
                            disabled={
                                loadingConversationId !== null ||
                                isCreatingChat
                            }
                        />

                        <button
                            type="submit"
                            className="send-button"
                            disabled={
                                !question.trim() ||
                                loadingConversationId !== null ||
                                isCreatingChat
                            }
                        >
                            {isCreatingChat ? 'Creating...' : 'Send'}
                        </button>
                    </form>

                    <p className="input-footer">
                        AI Healthcare Assistant can make mistakes.
                        Verify important insurance information.
                    </p>
                </footer>

            </main>
        </div>
    );
}

export default App;
