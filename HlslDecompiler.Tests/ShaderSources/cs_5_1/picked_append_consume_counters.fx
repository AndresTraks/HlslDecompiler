cbuffer C : register(b0)
{
	uint queue;
	uint list;
};

RWBuffer<float4> results : register(u0);
ConsumeStructuredBuffer<float4> queues[2] : register(u0, space1);
RWStructuredBuffer<uint> lists[2] : register(u0, space2);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	lists[list][lists[list].IncrementCounter()] = sv_dispatchthreadid.x;
	float4 t0 = queues[queue].Consume();
	results[sv_dispatchthreadid.x] = t0;
}
