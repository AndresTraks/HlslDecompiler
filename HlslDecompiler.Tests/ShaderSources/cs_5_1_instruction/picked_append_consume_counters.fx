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
	int r0;
	float r1;
	float4 r2;
	r0 = queue;
	float4 consumed0 = queues[r0.x].Consume();
	r2.x = consumed0.x;
	r2.y = consumed0.y;
	r2.z = consumed0.z;
	r2.w = consumed0.w;
	r0 = list;
	r1 = lists[r0.x].IncrementCounter();
	lists[r0.x][r1.x] = sv_dispatchthreadid.x;
	results[sv_dispatchthreadid.x] = r2;
}
