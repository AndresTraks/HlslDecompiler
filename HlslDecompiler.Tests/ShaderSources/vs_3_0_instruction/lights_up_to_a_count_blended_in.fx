float4x4 viewProj;
float3 lightPos[4];
float3 lightColor[4];
float4x4 world;
int lightCount;

struct VS_IN
{
	float4 position : POSITION;
	float4 normal : NORMAL;
};

struct VS_OUT
{
	float4 position : POSITION;
	float3 color : COLOR;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	float4 r4;
	r0.w = 2;
	r1.x = dot(i.normal.xyz, transpose(world)[0].xyz);
	r1.y = dot(i.normal.xyz, transpose(world)[1].xyz);
	r1.z = dot(i.normal.xyz, transpose(world)[2].xyz);
	r2.xyz = normalize(r1.xyz);
	r1.x = dot(i.position, transpose(world)[0]);
	r1.y = dot(i.position, transpose(world)[1]);
	r1.z = dot(i.position, transpose(world)[2]);
	r3.xyz = -r1.xyz + lightPos[0].xyz;
	r2.w = dot(r3.xyz, r3.xyz);
	r3.w = rsqrt(r2.w);
	r2.w = r2.w + 1;
	r2.w = 1 / r2.w;
	r3.xyz = r3.www * r3.xyz;
	r3.x = saturate(dot(r2.xyz, r3.xyz));
	r3.xyz = r3.xxx * lightColor[0].xyz;
	r3.xyz = r2.www * r3.xyz;
	r4.x = 0;
	r4.w = (r4.x < lightCount.x) ? 1 : 0;
	r4.xyz = r3.xyz * r4.www;
	r3.xyz = -r1.xyz + lightPos[1].xyz;
	r2.w = dot(r3.xyz, r3.xyz);
	r3.w = rsqrt(r2.w);
	r2.w = r2.w + 1;
	r2.w = 1 / r2.w;
	r3.xyz = r3.www * r3.xyz;
	r3.x = saturate(dot(r2.xyz, r3.xyz));
	r3.xyz = r3.xxx * lightColor[1].xyz;
	r0.xyz = r3.xyz * r2.www + r4.xyz;
	r2.w = (r4.w < lightCount.x) ? 1 : 0;
	r3 = lerp(r4, r0, r2.w);
	r0.xyz = -r1.xyz + lightPos[2].xyz;
	r0.w = dot(r0.xyz, r0.xyz);
	r4.x = rsqrt(r0.w);
	r0.w = r0.w + 1;
	r0.w = 1 / r0.w;
	r0.xyz = r0.xyz * r4.xxx;
	r0.x = saturate(dot(r2.xyz, r0.xyz));
	r0.xyz = r0.xxx * lightColor[2].xyz;
	r0.xyz = r0.xyz * r0.www + r3.xyz;
	r0.w = 3;
	r4.x = (r3.w < lightCount.x) ? 1 : 0;
	r2.w = r2.w * r4.x;
	r4 = lerp(r3, r0, r2.w);
	r0.x = (r4.w < lightCount.x) ? 1 : 0;
	r0.x = r0.x * r2.w;
	r0.yzw = -r1.xyz + lightPos[3].xyz;
	r2.w = dot(r0.yzw, r0.yzw);
	r3.x = rsqrt(r2.w);
	r2.w = r2.w + 1;
	r2.w = 1 / r2.w;
	r0.yzw = r0.yzw * r3.xxx;
	r0.y = saturate(dot(r2.xyz, r0.yzw));
	r0.yzw = r0.yyy * lightColor[3].xyz;
	r0.yzw = r2.www * r0.yzw;
	o.color = r0.xxx * r0.yzw + r4.xyz;
	r1.w = 1;
	o.position.x = dot(r1, transpose(viewProj)[0]);
	o.position.y = dot(r1, transpose(viewProj)[1]);
	o.position.z = dot(r1, transpose(viewProj)[2]);
	o.position.w = dot(r1, transpose(viewProj)[3]);

	return o;
}
