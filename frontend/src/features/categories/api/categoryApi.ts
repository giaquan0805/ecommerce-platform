import axiosClient from "../../../shared/api/axiosClient";
import type { components } from "../../../shared/api/schema";

export type CategoryResponse = components["schemas"]["CategoryResponse"];

export const getCategories = async () => {
	const response = await axiosClient.get<CategoryResponse[]>("/api/Categories");

	return response.data;
};
