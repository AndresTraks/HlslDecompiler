RWStructuredBuffer<float> results : register(u0);

groupshared int g0;
groupshared int g1;

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	if (all(sv_dispatchthreadid.xy == 0)) {
		g0 = 1065353216;
		g1 = 1073741824;
	}
	GroupMemoryBarrierWithGroupSync();
	results[sv_dispatchthreadid.x] = (float)sv_dispatchthreadid.y + asfloat(sv_dispatchthreadid.y < sv_dispatchthreadid.x ? g1 : g0);
}
