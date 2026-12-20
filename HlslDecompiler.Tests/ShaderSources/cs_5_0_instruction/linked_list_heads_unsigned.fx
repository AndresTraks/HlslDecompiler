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
	int3 r0;
	int2 r1;
	int r2;
	counter.InterlockedAdd(0, 1, r0.x);
	r0.y = ((uint)r0.x >= maxNodes) ? -1 : 0;
	if (r0.y != 0) {
		return;
	}
	InterlockedExchange(heads[sv_dispatchthreadid.xy], r0.x, r1.x);
	r0.yz = sv_dispatchthreadid.xy + int2(1, 0);
	InterlockedCompareExchange(heads[r0.yz], -1, r0.x, r2);
	r0.y = sv_dispatchthreadid.y + sv_dispatchthreadid.x;
	r0.y = asint((float)(uint)r0.y);
	r0.y = asint(asfloat(r0.y) * depthScale);
	r0.z = (r2.x == -1) ? -1 : 0;
	r0.z = r0.z & 1;
	r1.y = r0.z | r0.y;
	nodes[r0.x] = r1.xy;
}
