cbuffer C : register(b0)
{
	uint maxNodes;
	float depthScale;
};

RWTexture2D<uint> heads : register(u0);
RWStructuredBuffer<uint2> nodes : register(u1);
RWByteAddressBuffer counter : register(u2);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0;
	counter.InterlockedAdd(0, 1, t0);
	if (t0 >= maxNodes) return;
	uint t1;
	InterlockedExchange(heads[sv_dispatchthreadid.xy], t0, t1);
	uint t2;
	InterlockedCompareExchange(heads[sv_dispatchthreadid.xy + uint2(1, 0)], 0xffffffff, t0, t2);
	nodes[t0] = uint2(t1, (t2 == 0xffffffff ? 1 : 0) | asuint((float)(sv_dispatchthreadid.x + sv_dispatchthreadid.y) * depthScale));
}
