cbuffer C : register(b0)
{
	float dt;
	uint mask;
};

Buffer<float> rates;
RWBuffer<float> weights : register(u0);
RWBuffer<uint> counts : register(u1);
RWBuffer<uint2> pairs : register(u2);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = sv_dispatchthreadid.x * 2;
	float t1 = rates.Load(sv_dispatchthreadid.x);
	weights[t0] += t1 * dt;
	counts[sv_dispatchthreadid.y] += mask;
	uint2 t2 = pairs[sv_dispatchthreadid.x];
	pairs[sv_dispatchthreadid.x] = uint2(t2.x | mask, t2.y | sv_dispatchthreadid.y);
}
