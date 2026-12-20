float4x4 wvp;
float4 lightPos[4];
float4 lightColor[4];
float4x4 world;
float4 ambient;

struct VS_IN
{
	float4 position : POSITION;
	float4 normal : NORMAL;
	float4 texcoord : TEXCOORD;
};

struct VS_OUT
{
	float4 color : COLOR;
	float4 position : POSITION;
	float2 texcoord : TEXCOORD;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4 r0;
	float4 r1;
	float3 r2;
	float4 r3;
	o.position.x = dot(i.position, transpose(wvp)[0]);
	o.position.y = dot(i.position, transpose(wvp)[1]);
	o.position.z = dot(i.position, transpose(wvp)[2]);
	o.position.w = dot(i.position, transpose(wvp)[3]);
	r0.x = dot(i.normal.xyz, transpose(world)[0].xyz);
	r0.y = dot(i.normal.xyz, transpose(world)[1].xyz);
	r0.z = dot(i.normal.xyz, transpose(world)[2].xyz);
	r1.xyz = normalize(r0.xyz);
	r0.x = dot(i.position, transpose(world)[0]);
	r0.y = dot(i.position, transpose(world)[1]);
	r0.z = dot(i.position, transpose(world)[2]);
	r2 = -r0.xyz + lightPos[0].xyz;
	r0.w = dot(r2.xyz, r2.xyz);
	r0.w = rsqrt(r0.w);
	r2 = r0.www * r2.xyz;
	r0.w = 1 / r0.w;
	r0.w = r0.w * r0.w;
	r3.y = 1;
	r0.w = r0.w * lightPos[0].w + r3.y;
	r0.w = 1 / r0.w;
	r1.w = dot(r1.xyz, r2.xyz);
	r1.w = max(r1.w, 0);
	r2 = r1.www * lightColor[0].xyz;
	r2 = r2.xyz * r0.www + ambient.xyz;
	r3.xzw = -r0.xyz + lightPos[1].xyz;
	r0.w = dot(r3.xzw, r3.xzw);
	r0.w = rsqrt(r0.w);
	r3.xzw = r0.www * r3.xzw;
	r0.w = 1 / r0.w;
	r0.w = r0.w * r0.w;
	r0.w = r0.w * lightPos[1].w + r3.y;
	r0.w = 1 / r0.w;
	r1.w = dot(r1.xyz, r3.xzw);
	r1.w = max(r1.w, 0);
	r3.xzw = r1.www * lightColor[1].xyz;
	r2 = r3.xzw * r0.www + r2.xyz;
	r3.xzw = -r0.xyz + lightPos[2].xyz;
	r0.xyz = -r0.xyz + lightPos[3].xyz;
	r0.w = dot(r3.xzw, r3.xzw);
	r0.w = rsqrt(r0.w);
	r3.xzw = r0.www * r3.xzw;
	r0.w = 1 / r0.w;
	r0.w = r0.w * r0.w;
	r0.w = r0.w * lightPos[2].w + r3.y;
	r0.w = 1 / r0.w;
	r1.w = dot(r1.xyz, r3.xzw);
	r1.w = max(r1.w, 0);
	r3.xzw = r1.www * lightColor[2].xyz;
	r2 = r3.xzw * r0.www + r2.xyz;
	r0.w = dot(r0.xyz, r0.xyz);
	r0.w = rsqrt(r0.w);
	r0.xyz = r0.www * r0.xyz;
	r0.w = 1 / r0.w;
	r0.w = r0.w * r0.w;
	r0.w = r0.w * lightPos[3].w + r3.y;
	r0.w = 1 / r0.w;
	r0.x = dot(r1.xyz, r0.xyz);
	r0.x = max(r0.x, 0);
	r0.xyz = r0.xxx * lightColor[3].xyz;
	o.color.xyz = r0.xyz * r0.www + r2.xyz;
	o.color.w = 1;
	o.texcoord = i.texcoord.xy;

	return o;
}
