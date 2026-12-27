import { useMutation, useQueryClient } from "@tanstack/react-query";

import { addCartItem } from "../api/cartApi";

export const useAddCartItem = () => {
	const queryClient = useQueryClient();

	return useMutation({
		mutationFn: addCartItem,
		onSuccess: () => {
			queryClient.invalidateQueries({
				queryKey: ["cart"],
			});
		},
	});
};
