struct Item
{
	int count;
	float weight;
	uint4 flags;
};

RWStructuredBuffer<Item> items : register(u0);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	items[sv_dispatchthreadid.x].count = 1;
	items[sv_dispatchthreadid.x].weight = 1;
	items[sv_dispatchthreadid.x].flags.y = 2;
	items[sv_dispatchthreadid.x].flags.w = 3;
}
