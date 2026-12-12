float3 cameraPosition;
float ior;
samplerCUBE environment : register(s0);

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float3 r2;
	float4 r3;
	float4 r4;
	r0.x = 1 / ior.x;
	r0.y = r0.x * r0.x;
	r1.xyz = -cameraPosition.xyz + i.texcoord.xyz;
	r2 = normalize(r1.xyz);
	r1.xyz = normalize(i.texcoord1.xyz);
	r0.z = dot(r2.xyz, r1.xyz);
	r0.w = r0.z * -r0.z + 1;
	r0.y = r0.y * -r0.w + 1;
	r0.w = r0.w * -0.5625 + 1;
	r0.w = rsqrt(r0.w);
	r0.w = 1 / r0.w;
	r0.w = r0.z * 0.75 + r0.w;
	r3.xyz = r1.xyz * r0.www;
	r3.xyz = r2.xyz * 0.75 + -r3.xyz;
	r3 = texCUBE(environment, r3.xyz);
	r3.xyz = r3.xyz * 0.5;
	r0.w = (r0.y >= 0) ? 1 : 0;
	r0.xy = r0.ww * r0.xy;
	r0.y = rsqrt(r0.y);
	r0.y = 1 / r0.y;
	r0.y = r0.x * r0.z + r0.y;
	r0.z = r0.z + r0.z;
	r4.xyz = r1.xyz * -r0.zzz + r2.xyz;
	r4 = texCUBE(environment, r4.xyz);
	r0.yzw = r1.xyz * r0.yyy;
	r1.x = saturate(dot(-r2.xyz, r1.xyz));
	r0.xyz = r0.xxx * r2.xyz + -r0.yzw;
	r0 = texCUBE(environment, r0.xyz);
	r0.xyz = r0.xyz * 0.5 + r3.xyz;
	r0.w = -r1.x + 1;
	r1.xyz = -r0.xyz + r4.xyz;
	r1.w = r0.w * r0.w;
	r1.w = r1.w * r1.w;
	r0.w = r0.w * r1.w;
	o.xyz = r0.www * r1.xyz + r0.xyz;
	o.w = 1;

	return o;
}
