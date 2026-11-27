RWStructuredBuffer<float> results : register(u0);

groupshared int g0;
groupshared int g1;

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	r0.xy = (sv_dispatchthreadid.xy == int2(0, 0)) ? -1 : 0;
	r0.x = r0.y & r0.x;
	if (r0.x != 0) {
		g0 = 1065353216;
		g1 = 1073741824;
	}
	GroupMemoryBarrierWithGroupSync();
	r0.x = asint((float)(uint)sv_dispatchthreadid.y);
	r0.y = (sv_dispatchthreadid.y < sv_dispatchthreadid.x) ? -1 : 0;
	r0.z = g1;
	r0.w = g0;
	r0.y = (r0.y != 0) ? r0.z : r0.w;
	r0.x = asint(asfloat(r0.x) + asfloat(r0.y));
	results[sv_dispatchthreadid.x] = asfloat(r0.x);
}
