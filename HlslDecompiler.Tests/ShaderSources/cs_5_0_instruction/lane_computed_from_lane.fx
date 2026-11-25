cbuffer c : register(b0)
{
	int f;
	int w;
};

StructuredBuffer<int3> g0 : register(t0);
RWStructuredBuffer<int4> o : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int3 r1;
	int3 r2;
	int3 r3;
	r0.x = sv_dispatchthreadid.x + 1;
	r0.xyz = g0[r0.x];
	r1 = g0[sv_dispatchthreadid.x];
	r0.xyz = r0.xyz + -(r1.xyz);
	r1 = r1.xyz << int3(6, 6, 6);
	r0.xyz = r0.xyz * w + r1.xyz;
	r0.xyz = r0.xyz + int3(32, 32, 32);
	r0.xyz = r0.xyz >> int3(6, 6, 6);
	r1 = r0.xyz * int3(-31, -31, -31);
	r1 = r1.xyz >> int3(5, 5, 5);
	r1 = -r1.xyz;
	r2 = (r0.xyz < int3(0, 0, 0)) ? -1 : 0;
	r0.xyz = r0.xyz * int3(31, 31, 31);
	r3 = r0.xyz >> int3(5, 5, 5);
	r0.xyz = r0.xyz >> int3(6, 6, 6);
	r1 = (r2.xyz != 0) ? r1.xyz : r3.xyz;
	r2 = -r1.xyz;
	r2 = r2.xyz | int3(32768, 32768, 32768);
	r3 = (r1.xyz < int3(0, 0, 0)) ? -1 : 0;
	r1 = (r3.xyz != 0) ? r2.xyz : r1.xyz;
	r0.w = (f == 95) ? -1 : 0;
	r0.xyz = (r0.www != 0) ? r0.xyz : r1.xyz;
	r0.w = 15360;
	o[sv_dispatchthreadid.x] = r0;
}
