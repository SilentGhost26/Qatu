import "./styles/theme.css";
import "./styles/main.css";
import { mountSharedViews } from './views/sharedViews.js';
import { startRouter, stopRouter } from './routes/router.js';

if (import.meta.hot) {
  import.meta.hot.dispose(() => {
    stopRouter();
  });
}

mountSharedViews();
startRouter();
