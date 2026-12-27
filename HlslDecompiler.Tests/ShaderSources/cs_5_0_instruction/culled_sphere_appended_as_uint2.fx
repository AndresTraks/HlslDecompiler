cbuffer C : register(b0)
{
	float4 planes[6];
	uint count;
};

StructuredBuffer<float4> spheres : register(t0);
RWByteAddressBuffer counters : register(u0);
AppendStructuredBuffer<uint2> visible : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int2 r1;
	r0.x = (sv_dispatchthreadid.x >= count) ? -1 : 0;
	if (r0.x != 0) {
		return;
	}
	r0 = asint(spheres[sv_dispatchthreadid.x]);
	r1.x = asint(dot(planes[0].xyz, asfloat(r0.xyz)));
	r1.x = asint(asfloat(r1.x) + planes[0].w);
	r1.y = asint(dot(planes[1].xyz, asfloat(r0.xyz)));
	r1.y = asint(asfloat(r1.y) + planes[1].w);
	r1 = (-(asfloat(r0.ww)) < asfloat(r1.xy)) ? -1 : 0;
	r1.x = r1.y & r1.x;
	r1.y = asint(dot(planes[2].xyz, asfloat(r0.xyz)));
	r1.y = asint(asfloat(r1.y) + planes[2].w);
	r1.y = (-(asfloat(r0.w)) < asfloat(r1.y)) ? -1 : 0;
	r1.x = r1.y & r1.x;
	r1.y = asint(dot(planes[3].xyz, asfloat(r0.xyz)));
	r1.y = asint(asfloat(r1.y) + planes[3].w);
	r1.y = (-(asfloat(r0.w)) < asfloat(r1.y)) ? -1 : 0;
	r1.x = r1.y & r1.x;
	r1.y = asint(dot(planes[4].xyz, asfloat(r0.xyz)));
	r1.y = asint(asfloat(r1.y) + planes[4].w);
	r1.y = (-(asfloat(r0.w)) < asfloat(r1.y)) ? -1 : 0;
	r1.x = r1.y & r1.x;
	r0.x = asint(dot(planes[5].xyz, asfloat(r0.xyz)));
	r0.x = asint(asfloat(r0.x) + planes[5].w);
	r0.x = (-(asfloat(r0.w)) < asfloat(r0.x)) ? -1 : 0;
	r0.x = r0.x & r1.x;
	if (r0.x != 0) {
		counters.InterlockedAdd(0, 1, r0.x);
		r0.y = sv_dispatchthreadid.x;
		visible.Append(r0.yx);
	}
}
