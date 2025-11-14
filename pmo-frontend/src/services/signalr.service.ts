import * as signalR from '@microsoft/signalr';
import toast from 'react-hot-toast';

type MessageHandler = (data: any) => void;

class SignalRService {
  private projectHub?: signalR.HubConnection;
  private documentHub?: signalR.HubConnection;
  private isConnected = false;
  private reconnectTimer?: NodeJS.Timeout;

  async connectToProjectHub() {
    const token = localStorage.getItem('token');
    if (!token) return;

    try {
      this.projectHub = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/project', {
          accessTokenFactory: () => token,
        })
        .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
        .configureLogging(signalR.LogLevel.Information)
        .build();

      this.projectHub.onreconnecting(() => {
        console.log('Reconnecting to project hub...');
        this.isConnected = false;
      });

      this.projectHub.onreconnected(() => {
        console.log('Reconnected to project hub');
        this.isConnected = true;
        toast.success('Real-time connection restored');
      });

      this.projectHub.onclose(() => {
        console.log('Project hub connection closed');
        this.isConnected = false;
        this.scheduleReconnect();
      });

      await this.projectHub.start();
      this.isConnected = true;
      console.log('Connected to project hub');
    } catch (error) {
      console.error('Failed to connect to project hub:', error);
      this.scheduleReconnect();
    }
  }

  async connectToDocumentHub() {
    const token = localStorage.getItem('token');
    if (!token) return;

    try {
      this.documentHub = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/document', {
          accessTokenFactory: () => token,
        })
        .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
        .configureLogging(signalR.LogLevel.Information)
        .build();

      this.documentHub.onreconnecting(() => {
        console.log('Reconnecting to document hub...');
      });

      this.documentHub.onreconnected(() => {
        console.log('Reconnected to document hub');
      });

      this.documentHub.onclose(() => {
        console.log('Document hub connection closed');
      });

      await this.documentHub.start();
      console.log('Connected to document hub');
    } catch (error) {
      console.error('Failed to connect to document hub:', error);
    }
  }

  private scheduleReconnect() {
    if (this.reconnectTimer) {
      clearTimeout(this.reconnectTimer);
    }
    
    this.reconnectTimer = setTimeout(() => {
      this.connectToProjectHub();
    }, 5000);
  }

  async subscribeToProject(projectId: string) {
    if (this.projectHub?.state === signalR.HubConnectionState.Connected) {
      await this.projectHub.invoke('SubscribeToProject', projectId);
      console.log(`Subscribed to project ${projectId}`);
    }
  }

  async unsubscribeFromProject(projectId: string) {
    if (this.projectHub?.state === signalR.HubConnectionState.Connected) {
      await this.projectHub.invoke('UnsubscribeFromProject', projectId);
      console.log(`Unsubscribed from project ${projectId}`);
    }
  }

  async subscribeToDocument(documentId: string) {
    if (this.documentHub?.state === signalR.HubConnectionState.Connected) {
      await this.documentHub.invoke('SubscribeToDocument', documentId);
      console.log(`Subscribed to document ${documentId}`);
    }
  }

  async unsubscribeFromDocument(documentId: string) {
    if (this.documentHub?.state === signalR.HubConnectionState.Connected) {
      await this.documentHub.invoke('UnsubscribeFromDocument', documentId);
      console.log(`Unsubscribed from document ${documentId}`);
    }
  }

  onProjectUpdated(handler: MessageHandler) {
    this.projectHub?.on('ProjectUpdated', handler);
  }

  onDocumentProcessed(handler: MessageHandler) {
    this.documentHub?.on('DocumentProcessed', handler);
  }

  onMetricsRecalculated(handler: MessageHandler) {
    this.projectHub?.on('MetricsRecalculated', handler);
  }

  async disconnect() {
    if (this.reconnectTimer) {
      clearTimeout(this.reconnectTimer);
    }
    
    await this.projectHub?.stop();
    await this.documentHub?.stop();
    this.isConnected = false;
  }

  getConnectionState() {
    return {
      isConnected: this.isConnected,
      projectHub: this.projectHub?.state,
      documentHub: this.documentHub?.state,
    };
  }
}

export const signalRService = new SignalRService();