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
	Items[sv_dispatchthreadid.x].Tag = Tag;
	Items[sv_dispatchthreadid.x + 1].Offset = Offset;
	Items[sv_dispatchthreadid.x + 2].Scale = Scale;
	Items[sv_dispatchthreadid.x + 2].Offset = Offset;
}
