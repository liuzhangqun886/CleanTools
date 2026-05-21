import { useState, useRef } from 'react';
import { Sidebar } from './components/Sidebar';
import { Header } from './components/Header';
import { MainContent } from './components/MainContent';
import { WindowTitleBar } from './components/WindowTitleBar';
import { PluginProvider } from './contexts/PluginContext';
import { ThemeProvider } from './contexts/ThemeContext';
import { ResizableHandle, ResizablePanel, ResizablePanelGroup } from "./components/ui/resizable";
import type { ImperativePanelHandle } from "react-resizable-panels";

export default function App() {
  const [activeTab, setActiveTab] = useState('扫描清理');
  const [isCollapsed, setIsCollapsed] = useState(false);
  const sidebarRef = useRef<ImperativePanelHandle>(null);

  const toggleSidebar = () => {
    const sidebar = sidebarRef.current;
    if (sidebar) {
      if (isCollapsed) {
        sidebar.expand();
      } else {
        sidebar.collapse();
      }
    }
  };

  return (
    <ThemeProvider>
      <PluginProvider>
        <div className="flex flex-col h-screen bg-gray-50 dark:bg-gray-900 transition-colors">
          <WindowTitleBar />
          <div className="flex flex-1 overflow-hidden">
            <ResizablePanelGroup direction="horizontal">
              <ResizablePanel 
                ref={sidebarRef}
                defaultSize={18} 
                minSize={15} 
                maxSize={25} 
                collapsible={true}
                collapsedSize={4}
                onCollapse={() => setIsCollapsed(true)}
                onExpand={() => setIsCollapsed(false)}
                className={isCollapsed ? "min-w-[50px] transition-all duration-300 ease-in-out" : "transition-all duration-300 ease-in-out"}
              >
                <Sidebar 
                  activeTab={activeTab} 
                  setActiveTab={setActiveTab} 
                  isCollapsed={isCollapsed}
                  toggleSidebar={toggleSidebar}
                />
              </ResizablePanel>
              <ResizableHandle withHandle />
              <ResizablePanel defaultSize={82}>
                <div className="flex-1 flex flex-col h-full">
                  <Header />
                  <MainContent activeTab={activeTab} />
                </div>
              </ResizablePanel>
            </ResizablePanelGroup>
          </div>
        </div>
      </PluginProvider>
    </ThemeProvider>
  );
}