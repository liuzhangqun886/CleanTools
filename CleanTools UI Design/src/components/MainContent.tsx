import { ScanClean } from './content/ScanClean';
import { OfficialPlugins } from './content/OfficialPlugins';
import { ThirdPartyPlugins } from './content/ThirdPartyPlugins';
import { DataManagement } from './content/DataManagement';
import { SoftwareSettings } from './content/SoftwareSettings';
import { AboutUs } from './content/AboutUs';
import { SoftwareHelp } from './content/SoftwareHelp';

interface MainContentProps {
  activeTab: string;
}

export function MainContent({ activeTab }: MainContentProps) {
  const renderContent = () => {
    switch (activeTab) {
      case '扫描清理':
        return <ScanClean />;
      case '官方插件':
        return <OfficialPlugins />;
      case '三方插件':
        return <ThirdPartyPlugins />;
      case '数据管理':
        return <DataManagement />;
      case '软件设置':
        return <SoftwareSettings />;
      case '关于我们':
        return <AboutUs />;
      case '软件帮助':
        return <SoftwareHelp />;
      default:
        return <ScanClean />;
    }
  };

  return (
    <div className="flex-1 overflow-auto">
      {renderContent()}
    </div>
  );
}