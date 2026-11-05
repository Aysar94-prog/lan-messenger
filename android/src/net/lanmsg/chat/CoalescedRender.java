package net.lanmsg.chat;

import java.util.function.BooleanSupplier;
import java.util.function.Consumer;

/** Notifications may arrive with the engine monitor held. Never call engine/UI code
 * in request(): the posted drain releases this object's lock before doing any work. */
final class CoalescedRender {
  private final Consumer<Runnable> post,remove;
  private final BooleanSupplier current;
  private final Runnable render;
  private final Runnable drain=this::drain;
  private boolean stopped,queued,running,dirty;
  CoalescedRender(Consumer<Runnable> post,Consumer<Runnable> remove,BooleanSupplier current,Runnable render){this.post=post;this.remove=remove;this.current=current;this.render=render;}
  synchronized void request(){if(stopped)return;dirty=true;if(!queued&&!running){queued=true;post.accept(drain);}}
  synchronized void stop(){stopped=true;dirty=false;queued=false;remove.accept(drain);}
  private void drain(){
    synchronized(this){queued=false;if(stopped||!dirty)return;dirty=false;running=true;}
    try{if(current.getAsBoolean())render.run();else stop();}
    finally{synchronized(this){running=false;if(!stopped&&dirty&&!queued){queued=true;post.accept(drain);}}}
  }
}
