import { createApp } from 'vue'
import App from './App.vue'
import { installTooltip } from './lib/tooltip'
import './style.css'

createApp(App).mount('#app')
installTooltip()
