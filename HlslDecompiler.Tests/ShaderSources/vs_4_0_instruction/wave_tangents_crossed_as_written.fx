cbuffer C : register(b0)
{
	float4x4 viewProj;
	float time;
	float4 wave[4];
};

struct VS_IN
{
	float3 position : POSITION;
	float2 texcoord : TEXCOORD;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
	float2 texcoord : TEXCOORD;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4 r0;
	float4 r1;
	float4 r2;
	float3 r3;
	float3 r4;
	float4 r5;
	float r6;
	float3 r7;
	float r8;
	float4 r9;
	r0.x = 6.28318548 / wave[0].w;
	r0.y = 9.80000019 / r0.x;
	r0.y = sqrt(r0.y);
	r0.z = dot(wave[0].xy, wave[0].xy);
	r0.z = rsqrt(r0.z);
	r0.zw = r0.zz * wave[0].xy;
	r1.x = dot(r0.zw, i.position.xz);
	r0.y = -(r0.y) * time + r1.x;
	r0.y = r0.y * r0.x;
	r0.x = wave[0].z / r0.x;
	r1.x = sin(r0.y);
	r2.x = cos(r0.y);
	r1.yz = r0.xx * r0.zw;
	r3.y = r0.x * r1.x;
	r3.xz = r2.xx * r1.yz;
	r1.yzw = r3.xyz + i.position.xyz;
	r0.x = 6.28318548 / wave[1].w;
	r0.y = 9.80000019 / r0.x;
	r0.y = sqrt(r0.y);
	r2.y = dot(wave[1].xy, wave[1].xy);
	r2.y = rsqrt(r2.y);
	r2.yz = r2.yy * wave[1].xy;
	r2.w = dot(r2.yz, i.position.xz);
	r0.y = -(r0.y) * time + r2.w;
	r0.y = r0.y * r0.x;
	r0.x = wave[1].z / r0.x;
	r3.x = sin(r0.y);
	r4.x = cos(r0.y);
	r3.yz = r0.xx * r2.yz;
	r5.y = r0.x * r3.x;
	r5.xz = r4.xx * r3.yz;
	r1.yzw = r1.yzw + r5.xyz;
	r0.x = 6.28318548 / wave[2].w;
	r0.y = 9.80000019 / r0.x;
	r0.y = sqrt(r0.y);
	r2.w = dot(wave[2].xy, wave[2].xy);
	r2.w = rsqrt(r2.w);
	r3.yz = r2.ww * wave[2].xy;
	r2.w = dot(r3.yz, i.position.xz);
	r0.y = -(r0.y) * time + r2.w;
	r0.y = r0.y * r0.x;
	r0.x = wave[2].z / r0.x;
	r5.x = sin(r0.y);
	r6 = cos(r0.y);
	r4.yz = r0.xx * r3.yz;
	r7.y = r0.x * r5.x;
	r7.xz = r6.xx * r4.yz;
	r1.yzw = r1.yzw + r7.xyz;
	r0.x = 6.28318548 / wave[3].w;
	r0.y = 9.80000019 / r0.x;
	r0.y = sqrt(r0.y);
	r2.w = dot(wave[3].xy, wave[3].xy);
	r2.w = rsqrt(r2.w);
	r4.yz = r2.ww * wave[3].xy;
	r2.w = dot(r4.yz, i.position.xz);
	r0.y = -(r0.y) * time + r2.w;
	r0.y = r0.y * r0.x;
	r0.x = wave[3].z / r0.x;
	r7.x = sin(r0.y);
	r8 = cos(r0.y);
	r5.yz = r0.xx * r4.yz;
	r9.y = r0.x * r7.x;
	r9.xz = r8.xx * r5.yz;
	r9.xyz = r1.yzw + r9.xyz;
	r9.w = 1;
	o.sv_position.x = dot(r9, transpose(viewProj)[0]);
	o.sv_position.y = dot(r9, transpose(viewProj)[1]);
	o.sv_position.z = dot(r9, transpose(viewProj)[2]);
	o.sv_position.w = dot(r9, transpose(viewProj)[3]);
	r1.yzw = r0.zww * -(r0.zzw);
	r0.xy = r0.zw * wave[0].zz;
	r0.xy = r2.xx * r0.xy;
	r1.yzw = r1.yzw * wave[0].zzz;
	r1.xyz = r1.xxx * r1.yzw;
	r1.w = r0.x;
	r5.yzw = r1.wyx + float3(0, 0, 1);
	r0.zw = r1.yz;
	r0.xyz = r0.wzy + float3(1, 0, 0);
	r1.xyz = r2.yzz * -(r2.yyz);
	r2.xy = r2.yz * wave[1].zz;
	r2.xy = r4.xx * r2.xy;
	r1.xyz = r1.xyz * wave[1].zzz;
	r1.xyz = r3.xxx * r1.xyz;
	r1.w = r2.x;
	r5.yzw = r1.wyx + r5.yzw;
	r2.zw = r1.yz;
	r0.xyz = r0.xyz + r2.wzy;
	r1.xyz = r3.yzz * -(r3.yyz);
	r2.xy = r3.yz * wave[2].zz;
	r2.xy = r6.xx * r2.xy;
	r1.xyz = r1.xyz * wave[2].zzz;
	r1.xyz = r5.xxx * r1.xyz;
	r1.w = r2.x;
	r3 = r1.wyx + r5.yzw;
	r2.zw = r1.yz;
	r0.xyz = r0.xyz + r2.wzy;
	r1.xyz = r4.yzz * -(r4.yyz);
	r2.xy = r4.yz * wave[3].zz;
	r2.xy = r8.xx * r2.xy;
	r1.xyz = r1.xyz * wave[3].zzz;
	r1.xyz = r7.xxx * r1.xyz;
	r1.w = r2.x;
	r3 = r1.wyx + r3.xyz;
	r2.zw = r1.yz;
	r0.xyz = r0.xyz + r2.wzy;
	r1.xyz = r3.xyz * r0.xyz;
	r0.xyz = r0.zxy * r3.yzx + -(r1.xyz);
	r0.w = dot(r0.xyz, r0.xyz);
	r0.w = rsqrt(r0.w);
	o.normal = r0.www * r0.xyz;
	o.texcoord = i.texcoord.xy;

	return o;
}
