StructuredBuffer<float4> i : register(t0);
RWStructuredBuffer<float4> o : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	int r2;
	r0.x = sv_dispatchthreadid.x + 4;
	r0 = asint(i[r0.x]);
	r1 = asint(i[sv_dispatchthreadid.x]);
	r2 = (asfloat(r1.w) < asfloat(r0.w)) ? -1 : 0;
	int4 swapped0 = r0;
	r0 = (r2.x != 0) ? r1 : swapped0;
	r1 = (r2.x != 0) ? swapped0 : r1;
	r0 = asint(asfloat(r1) * float4(2, 2, 2, 2) + asfloat(r0));
	o[sv_dispatchthreadid.x] = asfloat(r0);
}
