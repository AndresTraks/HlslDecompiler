cbuffer C : register(b0)
{
	float dt;
	float damping;
};

RWStructuredBuffer<float4> particles : register(u0);

[numthreads(32, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int3 r0;
	float4 r1;
	float4 r2;
	float2 r3;
	r0.x = sv_dispatchthreadid.x << 1;
	r1.xyz = particles[r0.x].xyz;
	r0.y = r0.x + 1;
	r2.xyz = particles[r0.y].xyz;
	r2.xyz = r2.xyz * damping;
	r2.w = -(dt) * 9.80000019 + r2.y;
	r1.xzw = r2.wxz * dt + r1.yxz;
	r0.z = (r1.x < 0) ? -1 : 0;
	r3.x = -(r1.x);
	r3.y = r2.w * -0.5;
	r1.y = r2.w;
	r1.xy = (r0.zz != 0) ? r3.xy : r1.xy;
	particles[r0.x].xyz = r1.zxw;
	r2.y = r1.y;
	particles[r0.y].xyz = r2.xyz;
}
