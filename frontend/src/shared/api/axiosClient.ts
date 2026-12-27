import axios from "axios";
import { getStoredAuth } from "../../features/auth/utils/authStorage";

const axiosClient = axios.create({
	baseURL: import.meta.env.VITE_API_BASE_URL,
	timeout: 30000,
	headers: {
		Accept: "application/json",
	},
});

// Request Interceptor

axiosClient.interceptors.request.use((config) => {
	const auth = getStoredAuth();

	if (auth?.accessToken) {
		config.headers.Authorization = `Bearer ${auth.accessToken}`;
	}

	return config;
});

// Response Interceptor

axiosClient.interceptors.response.use(
	(response) => response,
	(error) => {
		const auth = getStoredAuth();

		if (
			error.response?.status === 401 &&
			auth?.accessToken &&
			error.config?.headers?.Authorization === `Bearer ${auth.accessToken}`
		) {
			window.dispatchEvent(new Event("auth:expired"));
		}

		return Promise.reject(error);
	},
);

export default axiosClient;
