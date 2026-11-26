cbuffer Params : register(b0)
{
	float3 Origin;
	uint Tag;
	float Scale;
	float3 Offset;
};

struct Item
{
	float3 Position;
	uint Tag;
	float Scale;
	float3 Offset;
};

RWStructuredBuffer<Item> Items : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int2 r0;
	Items[sv_dispatchthreadid.x].Tag = Tag;
	r0 = sv_dispatchthreadid.xx + int2(1, 2);
	Items[r0.x].Offset = Offset;
	Items[r0.y].Scale = Scale;
	Items[r0.y].Offset = Offset;
}
