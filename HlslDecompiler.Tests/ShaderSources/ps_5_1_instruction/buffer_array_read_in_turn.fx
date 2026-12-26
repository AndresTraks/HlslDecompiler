struct Light
{
	float3 position;
	float range;
	float3 color;
	float pad;
};

ConstantBuffer<Light> lights[4] : register(b0, space1);

struct PS_IN
{
	float3 position : POSITION;
	float3 normal : NORMAL;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	float3 r3;
	r0.xyz = -(i.position.xyz) + lights[0].position.xyz;
	r0.w = dot(r0.xyz, r0.xyz);
	r1.x = sqrt(r0.w);
	r1.x = r1.x / lights[0].range;
	r1.x = saturate(-(r1.x) + 1);
	r1.xyz = r1.xxx * lights[0].color.xyz;
	r1.w = dot(i.normal.xyz, i.normal.xyz);
	r1.w = rsqrt(r1.w);
	r2.xyz = r1.www * i.normal.xyz;
	r0.w = rsqrt(r0.w);
	r0.xyz = r0.www * r0.xyz;
	r0.x = saturate(dot(r2.xyz, r0.xyz));
	r0.yzw = -(i.position.xyz) + lights[1].position.xyz;
	r1.w = dot(r0.yzw, r0.yzw);
	r2.w = sqrt(r1.w);
	r2.w = r2.w / lights[1].range;
	r2.w = saturate(-(r2.w) + 1);
	r3 = r2.www * lights[1].color.xyz;
	r1.w = rsqrt(r1.w);
	r0.yzw = r0.yzw * r1.www;
	r0.y = saturate(dot(r2.xyz, r0.yzw));
	r0.yzw = r0.yyy * r3.xyz;
	r0.xyz = r1.xyz * r0.xxx + r0.yzw;
	r1.xyz = -(i.position.xyz) + lights[2].position.xyz;
	r0.w = dot(r1.xyz, r1.xyz);
	r1.w = sqrt(r0.w);
	r1.w = r1.w / lights[2].range;
	r1.w = saturate(-(r1.w) + 1);
	r3 = r1.www * lights[2].color.xyz;
	r0.w = rsqrt(r0.w);
	r1.xyz = r0.www * r1.xyz;
	r0.w = saturate(dot(r2.xyz, r1.xyz));
	r0.xyz = r3.xyz * r0.www + r0.xyz;
	r1.xyz = -(i.position.xyz) + lights[3].position.xyz;
	r0.w = dot(r1.xyz, r1.xyz);
	r1.w = sqrt(r0.w);
	r1.w = r1.w / lights[3].range;
	r1.w = saturate(-(r1.w) + 1);
	r3 = r1.www * lights[3].color.xyz;
	r0.w = rsqrt(r0.w);
	r1.xyz = r0.www * r1.xyz;
	r0.w = saturate(dot(r2.xyz, r1.xyz));
	o.xyz = r3.xyz * r0.www + r0.xyz;
	o.w = 1;

	return o;
}
