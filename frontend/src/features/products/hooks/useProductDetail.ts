import { useQuery } from "@tanstack/react-query";
import { getProductById } from "../api/productApi";

export const useProductDetail = (id: string) => {
	return useQuery({
		queryKey: ["product-detail", id],
		queryFn: () => getProductById(id),
		enabled: Boolean(id),
	});
};
