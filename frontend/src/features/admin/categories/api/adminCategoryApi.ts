import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

type AdminCategoryResponse = components["schemas"]["AdminCategoryResponse"];

type PagedCategoryResponse =
	components["schemas"]["PagedResultOfAdminCategoryResponse"];

type CreateCategoryRequest = components["schemas"]["CreateCategoryRequest"];

type UpdateCategoryRequest = components["schemas"]["UpdateCategoryRequest"];

interface CategoryQuery {
	Page: number;
	PageSize: number;
	Search?: string;
	IsActive?: boolean;
}

export const adminCategoryApi = {
	getCategories: async (params: CategoryQuery) => {
		const response = await axiosClient.get<PagedCategoryResponse>(
			"/api/admin/categories",
			{ params },
		);

		return response.data;
	},

	getCategoryById: async (id: string) => {
		const response = await axiosClient.get<AdminCategoryResponse>(
			`/api/admin/categories/${id}`,
		);

		return response.data;
	},

	getAllCategories: async () => {
		const categories: AdminCategoryResponse[] = [];
		let page = 1;

		while (true) {
			const response = await axiosClient.get<PagedCategoryResponse>(
				"/api/admin/categories",
				{
					params: {
						Page: page,
						PageSize: 50,
					},
				},
			);

			categories.push(...(response.data.items ?? []));

			if (!response.data.hasNextPage) break;

			page++;
		}

		return categories;
	},

	createCategory: async (request: CreateCategoryRequest) => {
		const response = await axiosClient.post<AdminCategoryResponse>(
			"/api/admin/categories",
			request,
		);

		return response.data;
	},

	updateCategory: async (id: string, request: UpdateCategoryRequest) => {
		const response = await axiosClient.put<AdminCategoryResponse>(
			`/api/admin/categories/${id}`,
			request,
		);

		return response.data;
	},

	activateCategory: async (id: string) => {
		await axiosClient.patch(`/api/admin/categories/${id}/activate`);
	},

	deactivateCategory: async (id: string) => {
		await axiosClient.patch(`/api/admin/categories/${id}/deactivate`);
	},
};
