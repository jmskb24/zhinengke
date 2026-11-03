import { loadEnv } from 'vite';
import uni from '@dcloudio/vite-plugin-uni';
import uniH5 from '@dcloudio/uni-h5-vite';
import path from 'path';
// import viteCompression from 'vite-plugin-compression';
import uniReadPagesV3Plugin from './sheep/router/utils/uni-read-pages-v3';
import mpliveMainfestPlugin from './sheep/libs/mplive-manifest-plugin';

// Keep HBuilderX and command-line runs rooted at the same Uni-App project.
const configuredUniInputDir = process.env.UNI_INPUT_DIR;
process.env.UNI_INPUT_DIR = configuredUniInputDir
  ? path.resolve(process.cwd(), configuredUniInputDir)
  : path.resolve(process.cwd());

// https://vitejs.dev/config/
export default (configEnv) => {
	const { command, mode } = configEnv;
	const env = loadEnv(mode, __dirname, 'SHOPRO_');
	const h5Dev = command === 'serve';
	if (h5Dev) process.env.UNI_PLATFORM = 'h5';
	const h5Plugins = h5Dev ? uniH5() : [];
	const h5CompilerOptions = h5Plugins.find((plugin) => plugin.uni)?.uni?.compilerOptions;
	return {
		envPrefix: "SHOPRO_",
		plugins: [
			uni(
				h5CompilerOptions
					? { vueOptions: { template: { compilerOptions: h5CompilerOptions } } }
					: {},
			),
			// viteCompression({
			// 	verbose: false
			// }),
			uniReadPagesV3Plugin({
				pagesJsonDir: path.resolve(process.cwd(), './pages.json'),
				includes: ['path', 'aliasPath', 'name', 'meta'],
			}),
			mpliveMainfestPlugin(env.SHOPRO_MPLIVE_ON)
		],
		server: {
			host: true,
			// open: true,
			port: env.SHOPRO_DEV_PORT,
			hmr: {
				overlay: true,
			},
		},
		optimizeDeps: {
			exclude: ['@dcloudio/uni-h5'],
		},
	};
};
