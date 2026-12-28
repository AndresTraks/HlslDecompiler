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
	uint t0 = fragments.IncrementCounter();
	uint t1;
	heads.InterlockedExchange(((uint)i.sv_position.y * width + (uint)i.sv_position.x) * 4, t0, t1);
	fragments[t0].color = ((((int)(255.001953 * i.color.y) << 8) | (int)(255.001953 * i.color.z)) | ((int)(255.001953 * i.color.x) << 16)) | ((int)(255.001953 * i.color.w) << 24);
	fragments[t0].depth = i.sv_position.z;
	fragments[t0].next = t1;
}
