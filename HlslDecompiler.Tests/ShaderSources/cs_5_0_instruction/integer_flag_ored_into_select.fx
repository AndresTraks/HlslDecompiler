cbuffer c : register(b0)
{
	int k;
};

StructuredBuffer<int4> t : register(t1);
RWStructuredBuffer<int4> u : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int3 r1;
	int3 r2;
	r0.x = (k >= 15) ? -1 : 0;
	r0.x = r0.x & 1;
	r0.yzw = t[sv_dispatchthreadid.x].xyz;
	r1 = (r0.yzw != 0) ? int3(0, 0, 0) : int3(1, 1, 1);
	r1 = r0.xxx | r1.xyz;
	r2 = r0.yzw << k;
	r0.xyz = r0.yzw + int3(7, 7, 7);
	r2 = r2.xyz >> int3(16, 16, 16);
	r0.xyz = (r1.xyz != 0) ? r0.xyz : r2.xyz;
	r0.w = 0;
	u[sv_dispatchthreadid.x] = r0;
}
