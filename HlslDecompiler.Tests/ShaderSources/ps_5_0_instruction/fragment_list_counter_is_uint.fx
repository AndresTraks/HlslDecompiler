cbuffer C : register(b0)
{
	uint width;
};

struct Fragment
{
	uint color;
	float depth;
	uint next;
};

RWStructuredBuffer<Fragment> fragments : register(u1);
RWByteAddressBuffer heads : register(u2);

struct PS_IN
{
	noperspective float4 sv_position : SV_Position;
	float4 color : COLOR;
};

void main(PS_IN i)
{
	int4 r0;
	int3 r1;
	int4 r2;
	r0.x = fragments.IncrementCounter();
	r0.yz = (uint2)i.sv_position.yx;
	r0.y = r0.y * width + r0.z;
	r0.y = r0.y << 2;
	heads.InterlockedExchange(r0.y, r0.x, r1.y);
	r2 = asint(i.color.zyxw * float4(255.001953, 255.001953, 255.001953, 255.001953));
	r2 = (int4)asfloat(r2);
	r0.yzw = r2.yzw << int3(8, 16, 24);
	r0.y = r0.y | r2.x;
	r0.y = r0.z | r0.y;
	r1.x = r0.w | r0.y;
	r1.z = asint(i.sv_position.z);
	fragments[r0.x].color = r1.x;
	fragments[r0.x].depth = asfloat(r1.z);
	fragments[r0.x].next = r1.y;
}
