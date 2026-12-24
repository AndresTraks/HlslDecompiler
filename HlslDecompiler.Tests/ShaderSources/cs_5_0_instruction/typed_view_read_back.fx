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
	int4 r0;
	int4 r1;
	r0.x = sv_dispatchthreadid.x << 1;
	r0.y = asint(weights[r0.x].x);
	r0.z = asint(rates.Load(sv_dispatchthreadid.x).x);
	r0.y = asint(asfloat(r0.z) * dt + asfloat(r0.y));
	weights[r0.x] = asfloat(r0.y);
	r0.x = counts[sv_dispatchthreadid.y].x;
	r0.x = r0.x + mask;
	counts[sv_dispatchthreadid.y] = r0.x;
	r0.xy = pairs[sv_dispatchthreadid.x].xy;
	r1.xzw = mask;
	r1.y = sv_dispatchthreadid.y;
	r0 = r0.xyxx | r1;
	pairs[sv_dispatchthreadid.x] = r0;
}
