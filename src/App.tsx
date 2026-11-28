import React from 'react';
import WpfPreviewPanel from './components/WpfPreviewPanel';

interface AppErrorBoundaryState {
  hasError: boolean;
  errorMessage: string;
}

class AppErrorBoundary extends React.Component<
  { children: React.ReactNode },
  AppErrorBoundaryState
> {
  constructor(props: { children: React.ReactNode }) {
    super(props);
    this.state = { hasError: false, errorMessage: '' };
  }

  static getDerivedStateFromError(error: unknown): AppErrorBoundaryState {
    const message = error instanceof Error ? error.message : 'حدث خطأ غير متوقع في الواجهة';
    return { hasError: true, errorMessage: message };
  }

  render() {
    if (this.state.hasError) {
      return (
        <div
          dir="rtl"
          className="max-w-lg mx-auto mt-16 bg-white border-2 border-[#632C91] rounded-2xl p-6 text-center shadow-xl space-y-4"
        >
          <h2 className="text-lg font-extrabold text-[#461D6B]">تنبيه استقرار النظام</h2>
          <p className="text-xs font-bold text-[#65577A]">
            تم التقاط خطأ عرض مؤقت وحماية بياناتك من الفقدان ({this.state.errorMessage}).
          </p>
          <button
            type="button"
            onClick={() => this.setState({ hasError: false, errorMessage: '' })}
            className="px-6 py-2.5 rounded-xl bg-gradient-to-b from-[#7940AA] to-[#471C6E] text-white text-xs font-bold shadow cursor-pointer"
          >
            استعادة الشاشة والبقاء في الجلسة
          </button>
        </div>
      );
    }
    return this.props.children;
  }
}

export default function App() {
  return (
    <div dir="rtl" className="min-h-screen bg-[#F4F1F8] text-[#1D162B] flex flex-col">
      <main className="flex-1 max-w-[1440px] w-full mx-auto p-3">
        <AppErrorBoundary>
          <WpfPreviewPanel />
        </AppErrorBoundary>
      </main>
    </div>
  );
}
