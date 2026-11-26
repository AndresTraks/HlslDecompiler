cbuffer c : register(b0)
{
	uint n;
};

StructuredBuffer<float4> t : register(t0);
RWStructuredBuffer<float4> o : register(u0);
RWStructuredBuffer<float4> p : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int r1;
	r0.x = asint(t[sv_dispatchthreadid.x].x);
	if (n != 0) {
		r0.z = sv_dispatchthreadid.x + 1;
		r0.z = asint(t[r0.z].x);
		r0.w = asint(asfloat(r0.z) + asfloat(r0.z));
		r0.z = asint(asfloat(r0.z) * 2 + asfloat(r0.x));
		r1 = (asfloat(r0.z) < 0.00999999978) ? -1 : 0;
		r0.xy = asint(asfloat(r0.zz) * float2(0.25, 3));
		r0.z = asint(sqrt(asfloat(r0.z)));
		r0.y = (r1.x != 0) ? r0.y : r0.z;
		o[sv_dispatchthreadid.x] = asfloat(r0.y);
		p[sv_dispatchthreadid.x] = asfloat(r0.w);
	}
	r0.y = sv_dispatchthreadid.x + 64;
	p[r0.y] = asfloat(r0.x);
}
