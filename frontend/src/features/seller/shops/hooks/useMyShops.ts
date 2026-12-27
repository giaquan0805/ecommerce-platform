import { useQuery } from "@tanstack/react-query";
import { shopApi } from "../api/shopApi";
import { useAuth } from "../../../auth/context/AuthContext";

export const useMyShops = () => {
	const { user } = useAuth();

	return useQuery({
		queryKey: ["my-shops", user?.userId],
		queryFn: shopApi.getMyShops,
		enabled: Boolean(user?.userId),
	});
};
