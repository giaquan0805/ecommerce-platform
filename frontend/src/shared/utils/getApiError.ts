import axios from "axios";

type ApiErrorResponse = {
	message?: string;
	title?: string;
	detail?: string;
	errors?: Record<string, string[]>;
};

export const getApiError = (error: unknown): string => {
	if (axios.isAxiosError<ApiErrorResponse>(error)) {
		const data = error.response?.data;

		if (data?.errors) {
			return Object.values(data.errors).flat().join("\n");
		}

		return (
			data?.detail ||
			data?.message ||
			data?.title ||
			"Không thể kết nối hoặc xử lý yêu cầu."
		);
	}

	return "Đã xảy ra lỗi. Vui lòng thử lại.";
};
