import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

type PagedProductResponse =
	components["schemas"]["PagedResultOfAdminProductListResponse"];

type AdminProductDetailResponse =
	components["schemas"]["AdminProductDetailResponse"];

interface ProductQuery {
	Page: number;
	PageSize: number;
	Search?: string;
	Status?: number;
	ShopId?: string;
	CategoryId?: string;
	IsBlockedByAdmin?: boolean;
	IsTryOnEnabled?: boolean;
}

export const adminProductApi = {
	getProducts: async (params: ProductQuery) => {
		const response = await axiosClient.get<PagedProductResponse>(
			"/api/admin/products",
			{ params },
		);

		return response.data;
	},

	getProductById: async (id: string) => {
		const response = await axiosClient.get<AdminProductDetailResponse>(
			`/api/admin/products/${id}`,
		);

		return response.data;
	},

	blockProduct: async (id: string, reason: string) => {
		await axiosClient.patch(`/api/admin/products/${id}/block`, { reason });
	},

	unblockProduct: async (id: string) => {
		await axiosClient.patch(`/api/admin/products/${id}/unblock`);
	},
};
