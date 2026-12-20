float4 lightPos[4] : register(c0);
float4 lightColor[4] : register(c4);
float4 fogParams : register(c8);
float3 fogColor : register(c9);
int lightCount;
sampler2D diffuseMap : register(s0);

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
	float3 texcoord2 : TEXCOORD2;
	float texcoord3 : TEXCOORD3;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	float3 r3;
	float4 r4;
	r0 = tex2D(diffuseMap, i.texcoord.xy);
	r1 = r0.w + -0.5;
	clip(r1);
	r1.xyz = lightPos[0].xyz + -i.texcoord1.xyz;
	r1.w = dot(r1.xyz, r1.xyz);
	r2.x = rsqrt(r1.w);
	r2.yzw = float3(0, 1, 0.1);
	r1.w = saturate(r1.w * -lightPos[0].w + r2.z);
	r1.xyz = r1.xyz * r2.xxx;
	r3 = normalize(i.texcoord2.xyz);
	r1.x = saturate(dot(r3.xyz, r1.xyz));
	r1.xyz = r1.xxx * lightColor[0].xyz;
	r1.xyz = r1.xyz * r1.www + 0.1;
	r1.xyz = (-lightCount.xxx >= 0) ? r2.www : r1.xyz;
	r4.xyz = lightPos[1].xyz + -i.texcoord1.xyz;
	r2.x = dot(r4.xyz, r4.xyz);
	r2.w = rsqrt(r2.x);
	r2.x = saturate(r2.x * -lightPos[1].w + r2.z);
	r4.xyz = r2.www * r4.xyz;
	r2.w = saturate(dot(r3.xyz, r4.xyz));
	r4.xyz = r2.www * lightColor[1].xyz;
	r4.xyz = r4.xyz * r2.xxx + r1.xyz;
	r4.w = 2;
	r1.w = (-lightCount.x >= 0) ? r2.y : r2.z;
	r2.x = r1.w + -lightCount.x;
	r1 = (r2.x >= 0) ? r1 : r4;
	r4.xyz = lightPos[2].xyz + -i.texcoord1.xyz;
	r2.y = dot(r4.xyz, r4.xyz);
	r2.w = rsqrt(r2.y);
	r2.y = saturate(r2.y * -lightPos[2].w + r2.z);
	r4.xyz = r2.www * r4.xyz;
	r2.w = saturate(dot(r3.xyz, r4.xyz));
	r4.xyz = r2.www * lightColor[2].xyz;
	r4.xyz = r4.xyz * r2.yyy + r1.xyz;
	r2.y = r1.w + -lightCount.x;
	r2.y = (r2.y >= 0) ? -0 : -1;
	r2.x = (r2.x >= 0) ? -0 : r2.y;
	r4.w = 3;
	r1 = (r2.x >= 0) ? r1 : r4;
	r4.xyz = lightPos[3].xyz + -i.texcoord1.xyz;
	r2.y = dot(r4.xyz, r4.xyz);
	r2.w = rsqrt(r2.y);
	r2.y = saturate(r2.y * -lightPos[3].w + r2.z);
	r4.xyz = r2.www * r4.xyz;
	r2.z = saturate(dot(r3.xyz, r4.xyz));
	r3 = r2.zzz * lightColor[3].xyz;
	r2.yzw = r3.xyz * r2.yyy + r1.xyz;
	r1.w = r1.w + -lightCount.x;
	r1.w = (r1.w >= 0) ? -0 : r2.x;
	r1.xyz = (r1.www >= 0) ? r1.xyz : r2.yzw;
	r2.xyz = r0.xyz * -r1.xyz + fogColor.xyz;
	r0.xyz = r0.xyz * r1.xyz;
	o.w = r0.w;
	r0.w = -fogParams.x + i.texcoord3.x;
	r0.w = saturate(r0.w * fogParams.y);
	r1.x = r0.w * fogParams.z;
	r1.xyz = r1.xxx * r2.xyz + r0.xyz;
	o.xyz = (-r0.www >= 0) ? r0.xyz : r1.xyz;

	return o;
}
