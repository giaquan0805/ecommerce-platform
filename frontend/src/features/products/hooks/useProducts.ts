import { useQuery } from "@tanstack/react-query";
import { getProducts, type ProductQueryParameters } from "../api/productApi";

export const useProducts = (params: ProductQueryParameters) => {
	return useQuery({
		queryKey: ["products", params],
		queryFn: () => getProducts(params),
	});
};
