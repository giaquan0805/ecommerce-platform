import axiosClient from "../../../shared/api/axiosClient";
import type { components, paths } from "../../../shared/api/schema";

export type ProductListResponse = components["schemas"]["ProductListResponse"];

export type PagedProductResponse =
	components["schemas"]["PagedResultOfProductListResponse"];

export type ProductQueryParameters = NonNullable<
	paths["/api/Products"]["get"]["parameters"]["query"]
>;

export const getProducts = async (params: ProductQueryParameters) => {
	const response = await axiosClient.get<PagedProductResponse>(
		"/api/Products",
		{ params },
	);

	return response.data;
};

export type ProductDetailResponse =
	components["schemas"]["ProductDetailResponse"];

export const getProductById = async (id: string) => {
	const response = await axiosClient.get<ProductDetailResponse>(
		`/api/Products/${id}`,
	);

	return response.data;
};
